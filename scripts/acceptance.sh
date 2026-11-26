#!/usr/bin/env bash
# End-to-end acceptance run against a running server (default http://localhost:5080).
# Required env: ADMIN_PASSWORD, DEMO_PASSWORD, TEST_PASSWORD (any value for new test accounts).
set -u
B=${BASE_URL:-http://localhost:5080}
ADMIN_PASSWORD=${ADMIN_PASSWORD:?set ADMIN_PASSWORD}
DEMO_PASSWORD=${DEMO_PASSWORD:?set DEMO_PASSWORD}
TEST_PASSWORD=${TEST_PASSWORD:?set TEST_PASSWORD}
set -e
RUN=$RANDOM$RANDOM
J() { python3 -c "import sys,json;d=json.load(sys.stdin);print(eval(sys.argv[1]))" "$1"; }
echo "== 1. customer registers =="
CUST=$(curl -s -X POST $B/api/auth/register -H 'Content-Type: application/json' -d '{"fullName":"عميل الاختبار","email":"test.customer'$RUN'@sanaa.dev","password":"'$TEST_PASSWORD'","phone":"01012345678"}')
CT=$(echo "$CUST" | J "d['token']"); echo "customer id: $(echo "$CUST" | J "d['user']['id']")"
echo "== 2. craftsman registers =="
CR=$(curl -s -X POST $B/api/auth/register-craftsman -H 'Content-Type: application/json' -d '{"fullName":"حرفي الاختبار","email":"test.craftsman'$RUN'@sanaa.dev","password":"'$TEST_PASSWORD'","phone":"01087654321","profession":"كهربائي","categoryIds":[1],"city":"القاهرة","area":"التجمع","experienceYears":5,"description":"كهربائي اختبار"}')
RT=$(echo "$CR" | J "d['token']"); CPID=$(echo "$CR" | J "d['user']['craftsmanProfileId']"); echo "craftsman profile: $CPID status: $(echo "$CR" | J "d['user']['approvalStatus']")"
echo "== search before approval (expect 0 new) =="
curl -s "$B/api/craftsmen?q=%D8%A7%D8%AE%D8%AA%D8%A8%D8%A7%D8%B1" | J "d['totalCount']"
echo "== 3. admin approves =="
AT=$(curl -s -X POST $B/api/auth/login -H 'Content-Type: application/json' -d '{"email":"admin@sanaa.local","password":"'$ADMIN_PASSWORD'"}' | J "d['token']")
curl -s -o /dev/null -w "approve:%{http_code}\n" -X PUT $B/api/admin/craftsmen/$CPID/approve -H "Authorization: Bearer $AT"
echo "== 4-6. search + profile =="
curl -s "$B/api/craftsmen?q=%D8%A7%D8%AE%D8%AA%D8%A8%D8%A7%D8%B1" | J "d['totalCount']"
curl -s -o /dev/null -w "profile:%{http_code}\n" $B/api/craftsmen/$CPID
echo "== 7. booking =="
TOM=$(date -d '+2 days' +%F)
BK=$(curl -s -X POST $B/api/bookings -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d "{\"craftsmanProfileId\":$CPID,\"serviceCategoryId\":1,\"description\":\"تركيب فيش ومفاتيح\",\"preferredDate\":\"$TOM\",\"preferredTime\":\"10:00\",\"serviceAddress\":\"شارع الاختبار 5\"}")
BID=$(echo "$BK" | J "d['id']"); echo "booking $BID status: $(echo "$BK" | J "d['status']")"
echo "== invalid transition: complete from Pending (expect 400) =="
curl -s -o /dev/null -w "%{http_code}\n" -X PUT $B/api/bookings/$BID/complete -H "Authorization: Bearer $RT"
echo "== 8-9. craftsman accepts =="
curl -s -X PUT $B/api/bookings/$BID/accept -H "Authorization: Bearer $RT" | J "d['status']"
curl -s -X PUT $B/api/bookings/$BID/confirm -H "Authorization: Bearer $RT" | J "d['status']"
curl -s -X PUT $B/api/bookings/$BID/start -H "Authorization: Bearer $RT" | J "d['status']"
echo "== 10. customer tracks =="
curl -s "$B/api/bookings/$BID" -H "Authorization: Bearer $CT" | J "d['status']"
echo "== 11. messaging =="
CONV=$(curl -s -X POST $B/api/conversations -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d "{\"craftsmanProfileId\":$CPID}" | J "d['id']")
curl -s -X POST $B/api/conversations/$CONV/messages -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d '{"content":"متى تصل؟"}' | J "d['content']"
curl -s $B/api/conversations/$CONV/messages -H "Authorization: Bearer $RT" | J "len(d['items'])"
echo "== unauthorized conversation access (register another customer) =="
C2T=$(curl -s -X POST $B/api/auth/register -H 'Content-Type: application/json' -d '{"fullName":"دخيل","email":"intruder'$RUN'@sanaa.dev","password":"'$TEST_PASSWORD'","phone":"01099999999"}' | J "d['token']")
curl -s -o /dev/null -w "intruder:%{http_code}\n" $B/api/conversations/$CONV/messages -H "Authorization: Bearer $C2T"
echo "== 12. complete =="
curl -s -X PUT $B/api/bookings/$BID/complete -H "Authorization: Bearer $RT" | J "d['status']"
echo "== 13-14. review + rating =="
curl -s -X POST $B/api/reviews -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d "{\"bookingId\":$BID,\"rating\":5,\"comment\":\"ممتاز\"}" | J "d['rating']"
echo "duplicate review (expect 409):"
curl -s -o /dev/null -w "%{http_code}\n" -X POST $B/api/reviews -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d "{\"bookingId\":$BID,\"rating\":4}"
curl -s $B/api/craftsmen/$CPID | J "(d['averageRating'], d['reviewCount'])"
echo "== review on non-completed booking (expect 400) =="
BK2=$(curl -s -X POST $B/api/bookings -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d "{\"craftsmanProfileId\":$CPID,\"serviceCategoryId\":1,\"description\":\"عمل آخر\",\"preferredDate\":\"$TOM\",\"preferredTime\":\"12:00\",\"serviceAddress\":\"شارع 1\"}" | J "d['id']")
curl -s -o /dev/null -w "%{http_code}\n" -X POST $B/api/reviews -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d "{\"bookingId\":$BK2,\"rating\":5}"
echo "== cancel pending booking as customer =="
curl -s -X PUT $B/api/bookings/$BK2/cancel -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d '{"reason":"غيرت رأيي"}' | J "d['status']"
echo "== 15. admin dashboard =="
curl -s $B/api/admin/dashboard -H "Authorization: Bearer $AT" | J "(d['totalUsers'],d['totalCraftsmen'],d['totalBookings'],d['completedBookings'])"
echo "== customer blocked from admin (expect 403) =="
curl -s -o /dev/null -w "%{http_code}\n" $B/api/admin/dashboard -H "Authorization: Bearer $CT"
echo "== notifications =="
curl -s "$B/api/notifications" -H "Authorization: Bearer $RT" | J "d['unreadCount']"
echo "== availability: book outside hours (craftsman sets 9-10 only) =="
curl -s -o /dev/null -w "%{http_code}\n" -X PUT $B/api/craftsmen/availability -H "Authorization: Bearer $RT" -H 'Content-Type: application/json' -d "{\"slots\":[{\"dayOfWeek\":$(date -d '+3 days' +%w),\"startTime\":\"09:00\",\"endTime\":\"10:00\"}]}"
D3=$(date -d '+3 days' +%F)
curl -s -X POST $B/api/bookings -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d "{\"craftsmanProfileId\":$CPID,\"serviceCategoryId\":1,\"description\":\"خارج المواعيد\",\"preferredDate\":\"$D3\",\"preferredTime\":\"15:00\",\"serviceAddress\":\"شارع 2\"}" | J "d['error']['code']"
curl -s -X POST $B/api/bookings -H "Authorization: Bearer $CT" -H 'Content-Type: application/json' -d "{\"craftsmanProfileId\":$CPID,\"serviceCategoryId\":1,\"description\":\"داخل المواعيد\",\"preferredDate\":\"$D3\",\"preferredTime\":\"09:30\",\"serviceAddress\":\"شارع 2\"}" | J "d['status']"
echo "ALL ACCEPTANCE CHECKS DONE"
