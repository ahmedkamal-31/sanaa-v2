# Sanaa (صنعة) — Requirement Coverage Matrix

Per-feature status against the 25-section specification.
**Done** = implemented and verified by automated tests and/or a driven browser run.
**Partial** = implemented with the stated limitation. **Missing** = not implemented.

## 1–2. Scope and existing-project analysis
| Feature | Status | Notes |
|---|---|---|
| Real marketplace (not a mockup) | Done | Real DB, auth, business logic end to end. |
| Existing-project analysis | Done | Security and architecture audit of the previous version documented separately for the owner; the old repo is untouched and used as reference only. |

## 3. Technology stack
| Feature | Status | Notes |
|---|---|---|
| React + TypeScript + Vite + Router + Axios | Done | |
| ASP.NET Core 8 Web API + EF Core + Identity + JWT + SignalR | Done | |
| SQL Server production provider | Partial | Migrations (`src/Sanaa.Api/Data/Migrations`) and `database/InitialCreate.sql` generated with the SQL Server provider, but never executed against a live SQL Server (none available in the build environment). Dev runs on SQLite via `Database:Provider`. **Provider verification is an open environment gap, not a user decision.** |

## 4–5. Roles, authentication, authorization
| Feature | Status | Notes |
|---|---|---|
| Customer / Craftsman / Admin roles | Done | Server-enforced on every protected endpoint; tested. |
| Register (customer + craftsman with categories) | Done | |
| Login with JWT (7-day expiry) | Done | |
| Logout with real token revocation | Done | Security-stamp rotation; old tokens rejected on next request; tested. |
| Suspension revokes live sessions | Done | Per-request validation + stamp rotation on suspend; tested. |
| Rate limiting on auth endpoints | Done | 60/min per IP, configurable (`RateLimit:PermitLimit`). |
| Password reset / email verification | Missing | No email infrastructure configured; conditional on that decision. Accounts are auto-confirmed in dev. |

## 6. Customer pages
| Feature | Status | Notes |
|---|---|---|
| Home (categories, featured, search) | Done | |
| Search with text/category/city/rating filters + sorting + pagination | Done | |
| Craftsman profile (portfolio, reviews, availability, similar) | Done | |
| 5-step booking wizard (category, description + attachments, date/time, address, review) | Done | Driven through the UI in the browser E2E. |
| Customer dashboard (status filter tabs, counts) | Done | |
| Booking details (timeline, cancel, review, chat) | Done | |
| Notifications page, messages pages | Done | |
| Loading / error / empty states | Done | Shared components on all list/detail pages. |

## 7. Craftsman pages
| Feature | Status | Notes |
|---|---|---|
| Dashboard (stats, request/active/history tabs) | Done | |
| Accept / reject / confirm / start / complete actions | Done | |
| Availability weekly editor | Done | |
| Unavailable-dates editor (add/remove) | Done | |
| Portfolio: upload, edit title/description, delete | Done | Edit UI added; API + UI verified. |
| Profile editor (incl. categories, city/area, radius) | Done | |
| Profile image upload | Done | |

## 8. Location
| Feature | Status | Notes |
|---|---|---|
| Coordinates, Haversine distance, nearby endpoint, radius filter, "near me" button | Done | |
| Interactive map tiles | Missing | Conditional: needs map-provider decision (tiles/key). Distance search works without it. |

## 9. Messaging and notifications
| Feature | Status | Notes |
|---|---|---|
| Conversations + messages, SignalR realtime + polling fallback | Done | |
| Access control on conversations (participants only) | Done | Tested (intruder gets 404). |
| Notifications on: booking request/accept/reject/confirm/start/complete/cancel, new message, new review, account approval/rejection | Done | |
| Appointment reminder | Done | Background sweep (30 min) notifies both parties for bookings today/tomorrow in Accepted/Confirmed/InProgress; sent once per booking; tested. |
| Mark as read / unread count | Done | |

## 10. Booking business logic
| Feature | Status | Notes |
|---|---|---|
| State machine Pending→Accepted/Rejected→Confirmed→InProgress→Completed + cancellation | Done | Role-checked transitions; tested incl. invalid-transition 400. |
| Availability windows + closed dates enforcement | Done | Tested (outside_hours). |
| Slot conflict (craftsman double-booking) | Done | |
| Duplicate booking by same customer at same slot | Done | App check + unique filtered index; parallel-request test. |
| "Available today" derived from real schedule | Done | Window still open (Cairo time), not a closed date, no active booking in the window. |

## 11–12. Database and API
| Feature | Status | Notes |
|---|---|---|
| All entities, relations, indexes, check constraint | Done | See migration + SQL script. |
| Full REST surface per spec | Done | Auth, categories, craftsmen, bookings, reviews, conversations, notifications, users, admin. |

## 13–14. UI/UX and frontend architecture
| Feature | Status | Notes |
|---|---|---|
| Arabic RTL, responsive (desktop + mobile), hamburger menu with touch targets | Done | Mobile screenshots verified. |
| Inline SVG icon system (no emoji-font dependency) | Done | |
| Fractional star ratings (RTL-aligned) | Done | |
| Demo data visibly labeled | Done | Badge on cards/profiles/reviews + banner + footer notice. |

## 15–16. Security and uploads
| Feature | Status | Notes |
|---|---|---|
| JWT validation incl. issuer/audience/lifetime/key + per-request user state | Done | |
| Profile/portfolio uploads: type, size (5MB), magic-byte content validation, safe names | Done | Tested (role 403, fake image 400). |
| Booking attachments private | Done | Stored outside web root; served only via authorized endpoint (owner customer / assigned craftsman / admin); anonymous 401, stranger 404, traversal rejected; tested. |
| Passwords hashed (Identity PBKDF2) | Done | |

## 17–18. Performance and errors
| Feature | Status | Notes |
|---|---|---|
| Pagination clamping, DB indexes, AsNoTracking reads | Done | |
| Global error middleware, stable error codes, Arabic messages, model validation | Done | |

## 19. Admin dashboard
| Feature | Status | Notes |
|---|---|---|
| Live stats (users, craftsmen, bookings, reviews) — no hardcoded numbers | Done | |
| Craftsmen approval/rejection with notification | Done | Tested (hidden until approved). |
| Users table: search, role filter, pagination, suspend/activate | Done | |
| Reviews hide/show; category management | Done | |
| User reports: submit report on craftsman or review, one report per target per user, no self-reports, admin notified | Done | `POST /api/reports`; UI on craftsman profile + per review; tested (401 anonymous, 400 self, 409 duplicate). |
| Admin reports queue: open/resolved/dismissed filters, resolve/dismiss with note, reporter notified | Done | `/api/admin/reports`; non-admin 403, double-resolve 400; tested. Screenshot in docs/shots. |
| Health monitoring endpoint | Done | `/health` returns status + live DB connectivity check (200/503). |

## 20–22. Seed, testing, deployment
| Feature | Status | Notes |
|---|---|---|
| Seed data (roles, admin, 7 categories, 8 craftsmen, customers, completed bookings + reviews) | Done | All demo accounts flagged and labeled. |
| Integration tests | Done | 19 tests passing. |
| Scripted acceptance (15-step workflow + negative guards) | Done | `scripts/acceptance.sh`. |
| Browser full-flow E2E | Done | `scripts/e2e-browser.mjs` — 9/9 through the real UI. |
| One-command dev bootstrap from clean extract | Done | `scripts/dev-setup.sh` generates secrets locally; no fixed secrets in the package. |
| Deployment to a host | Missing | Awaiting hosting/GitHub decision from the owner. |

## 23–25. Process
| Feature | Status | Notes |
|---|---|---|
| Staged implementation with verification | Done | |
| Final acceptance workflow | Done | All 15 steps pass. |
| Honest status, no fake data, no unverified claims | Done | This matrix is the source of truth. |

## Summary of open items
1. **SQL Server live verification** — environment gap; migrations and script ready.
2. **Map tiles UI** — conditional on map-provider decision.
3. **Password reset / email verification** — conditional on email infrastructure.
4. **Hosting/GitHub destination** — owner decision pending.
