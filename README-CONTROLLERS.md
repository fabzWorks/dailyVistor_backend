# Controllers aur frontend calls

Har table mein backend action, uska kaam aur woh frontend file hai jahan HTTP call hoti hai. **—** ka matlab hai current `smart-visitor-next/src` mein us action ki HTTP call nahi mili. Shared screen flows table ke neeche diye hain.

## Controllers

- [UserController](#usercontroller)
- [AddressController](#addresscontroller)
- [AlternateController](#alternatecontroller)
- [AttendanceController](#attendancecontroller)
- [AuthController](#authcontroller)
- [CatalogController](#catalogcontroller)
- [NotificationController](#notificationcontroller)
- [OutOfStationController](#outofstationcontroller)
- [PaymentController](#paymentcontroller)
- [ProjectClockController](#projectclockcontroller)
- [ServiceController](#servicecontroller)
- [ServiceProviderController](#serviceprovidercontroller)
- [ServiceRequestController](#servicerequestcontroller)
- [ShiftController](#shiftcontroller)
- [SubscriptionController](#subscriptioncontroller)
- [SubscriptionresController](#subscriptionrescontroller)
- [TestController](#testcontroller)

## UserController

Backend source [UserController.cs](Controllers/UserController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `Create` | `POST /api/user` | Email aur password validate karke user account create karta hai. | — |
| `GetAll` | `GET /api/user` | Users ki list profile fields, addresses aur resident subscriptions ke saath deta hai. | [Users List (`/test`)][test] |
| `GetById` | `GET /api/user/{id}` | Ek user ki profile, addresses aur resident subscriptions deta hai. | [Resident / Visitor Dashboard][dashboard], [Shared Edit Profile][edit] |
| `Update` | `PUT /api/user/{id}` | User ka naam, gender, contact aur profile image update karta hai. | — |
| `UpdateFullProfile` | `PUT /api/user/{id}/profile` | Profile aur optional password update karta hai. Diye gaye data par address aur provider settings bhi save karta hai. | [Shared Edit Profile][edit] |
| `Delete` | `DELETE /api/user/{id}` | User ID se account delete karta hai. | — |
| `UpdateRadius` | `PUT /api/user/{id}/radius` | User ke proximity-alert radius ko meters mein save karta hai. | — |

- [Resident Profile][rp] aur [Visitor Profile][vp] profile data dashboard se lete hain aur [Shared Edit Profile][edit] kholte hain.
- `CreateUser` database mein naya account insert karta hai. [Unified Signup][signup] se `AuthController.Register` is helper ko call karta hai.
- `UpdateUser` profile fields save karta hai. Is helper ko `Update` aur `UpdateFullProfile` call karte hain.

## AddressController

Backend source [AddressController.cs](Controllers/AddressController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `Create` | `POST /api/address` | User ke liye address create karta hai. | — |
| `GetAll` | `GET /api/address` | Saved addresses list karta hai. | — |
| `GetById` | `GET /api/address/{id}` | Address ID se ek address deta hai. | — |
| `GetByUserId` | `GET /api/address/user/{userId}` | User ID se uske addresses deta hai. | [Resident / Visitor Dashboard][dashboard], [Shared Edit Profile][edit] |
| `Update` | `PUT /api/address/{id}` | Saved address aur coordinates update karta hai. | — |
| `Delete` | `DELETE /api/address/{id}` | Address delete karta hai. | — |
| `GetNearby` | `GET /api/address/nearby` | Current user ki location se qareebi users dhoondta hai. Role aur service filter kar sakta hai. | — |

- Signup mein address `AuthController.Register` ke through save hota hai. [Shared Edit Profile][edit] mein `UserController.UpdateFullProfile` ke through address upsert hota hai.

## AlternateController

Backend source [AlternateController.cs](Controllers/AlternateController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `GetByUser` | `GET /api/alternate/user/{userId}` | User ke saved neighbours ya coworkers list karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `Create` | `POST /api/alternate` | Alternate contact create ya update karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `Delete` | `DELETE /api/alternate/{id}` | User ka saved alternate remove karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `UpdateStatus` | `PUT /api/alternate/{id}/status` | Saved alternate ka status badalta hai. | — |
| `AcceptRequest` | `POST /api/alternate/accept-request` | Naam par based neighbour request accept karta hai aur connection save karta hai. | — |
| `RejectRequest` | `POST /api/alternate/reject-request` | Naam par based neighbour request reject karta hai. | — |
| `GetNearbyCandidates` | `GET /api/alternate/nearby` | Radius aur role se neighbours ya coworkers dhoondta hai. | [Resident / Visitor Dashboard][dashboard] |
| `GetInvitations` | `GET /api/alternate/invitations/user/{userId:int}` | User ki sent aur received alternate invitations deta hai. | [Resident / Visitor Dashboard][dashboard] |
| `SendInvitation` | `POST /api/alternate/invitations` | Do accounts ke darmiyan connection invitation bhejta hai. | [Resident / Visitor Dashboard][dashboard] |
| `RespondToInvitation` | `PUT /api/alternate/invitations/{id:int}` | Pending invitation accept, reject ya cancel karta hai. | [Resident / Visitor Dashboard][dashboard] |

- [Resident Profile][rp] aur [Visitor Profile][vp] nearby search aur invitation ke liye dashboard callbacks use karte hain. Invitation reply aur cancel actions [Resident Notifications][rn] aur [Visitor Notifications][vn] mein hain.

## AttendanceController

Backend source [AttendanceController.cs](Controllers/AttendanceController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `GetBySubscription` | `GET /api/attendance/subscription/{subscriptionId}` | Ek subscription ke attendance records month aur year ke hisaab se deta hai. | [Resident Home Deliveries / Service Detail][rd], [Visitor's Resident Record Detail][record] |
| `GetAdjustmentRequests` | `GET /api/attendance/adjustment-requests/user/{userId}` | User ko uski service-day change requests deta hai. | [Resident / Visitor Dashboard][dashboard] |
| `GetTodayJobs` | `GET /api/attendance/today/{providerId}` | Provider ki selected date ki jobs aur delivery states deta hai. | [Resident / Visitor Dashboard][dashboard], [Visitor Home][vh] |
| `GetResidentSchedule` | `GET /api/attendance/resident/{residentId}` | Resident ki selected date ki scheduled visits aur delivery states deta hai. | [Resident / Visitor Dashboard][dashboard], [Resident Home Deliveries / Service Detail][rd] |
| `MarkVisit` | `POST /api/attendance/visit` | Visit status aur request mein di gayi notes save karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `CheckTimeouts` | `POST /api/attendance/check-timeouts` | Attendance timeouts process karke records update karta hai. | — |
| `AdjustDay` | `POST /api/attendance/adjust` | Scheduled service ke ek din ka adjustment direct apply karta hai. | — |
| `RequestAdjustment` | `POST /api/attendance/request-adjustment` | Provider ko service-day modification request bhejta hai. | [Resident / Visitor Dashboard][dashboard] |
| `RespondAdjustment` | `POST /api/attendance/respond-adjustment` | Provider ka service-day request par accept ya decline save karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `SaveInstructions` | `POST /api/attendance/instructions` | Subscription ki selected visit ke delivery instructions save karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `GetProviderWeekdayTimeline` | `GET /api/attendance/provider/{providerId}/weekday/{dayName}` | Provider ke liye weekday aur optional location par timeline banata hai. | — |
| `GetResidentWeekdaySchedule` | `GET /api/attendance/resident/{residentId}/weekday/{dayName}` | Resident ki weekday-wise subscription schedule deta hai. | — |
| `GetActivity` | `GET /api/attendance/activity/{userId}` | User aur role ke hisaab se visit activity deta hai. | — |
| `StartTrip` | `POST /api/attendance/start-trip` | Aaj ki active subscription ka delivery trip start karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `ProximityAlert` | `POST /api/attendance/proximity-alert` | ETA aur distance se resident ko arrival alert bhejne ka decision process karta hai. | [Resident / Visitor Dashboard][dashboard] |

- Resident ki visit confirmation aur instructions [Resident Home Deliveries / Service Detail][rd] aur [Resident Notifications][rn] se dashboard ke through jati hain. Service-day change [Service Detail][rd] se request aur [Visitor Notifications][vn] se respond hoti hai.
- [Visitor Home][vh] aur [Visitor Map][vm] ke delivery actions [Visitor Portal][visitor] aur dashboard callbacks se backend tak jate hain.

## AuthController

Backend source [AuthController.cs](Controllers/AuthController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `Register` | `POST /api/auth/register`, `POST /api/residents/signup`, `POST /api/visitors/signup` | Account create karta hai aur role ke mutabiq address aur provider setup save karta hai. | [Unified Signup][signup] |
| `Login` | `POST /api/auth/login`, `POST /api/residents/login`, `POST /api/visitors/login` | Credentials verify karke signed-in user ki details deta hai. | [Unified Login][login] |

## CatalogController

Backend source [CatalogController.cs](Controllers/CatalogController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `GetServices` | `GET /api/catalog/services` | Available services list karta hai. | — |
| `GetProducts` | `GET /api/catalog/products` | Products list karta hai aur service ID ka optional filter lagata hai. | [Unified Signup][signup], [Shared Edit Profile][edit] |
| `GetProviderPrices` | `GET /api/catalog/providers/{providerId}/prices` | Provider ka product price list deta hai. | [Unified Signup][signup], [Shared Edit Profile][edit], [Resident Request Service][req] |
| `SetProviderPrice` | `POST /api/catalog/providers/{providerId}/prices` | Provider ke product ki price create ya update karta hai. | [Unified Signup][signup], [Shared Edit Profile][edit] |
| `RemoveProviderPrice` | `DELETE /api/catalog/providers/{providerId}/prices/{productId}` | Provider ke price list se product entry remove karta hai. | [Unified Signup][signup], [Shared Edit Profile][edit] |

## NotificationController

Backend source [NotificationController.cs](Controllers/NotificationController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `GetByUser` | `GET /api/notification/user/{userId}` | User ki notifications list karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `Create` | `POST /api/notification` | User ID se notification create karta hai. | — |
| `SendToName` | `POST /api/notification/send-to-name` | Recipient name se user dhoond kar notification bhejta hai. | — |
| `MarkAsRead` | `PUT /api/notification/{id}/read` | User ki notification read mark karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `Delete` | `DELETE /api/notification/{id}` | User ki notification dismiss ya delete karta hai. | [Resident / Visitor Dashboard][dashboard] |

- [Resident Notifications][rn] aur [Visitor Notifications][vn] dashboard ke through notifications read aur dismiss karti hain.

## OutOfStationController

Backend source [OutOfStationController.cs](Controllers/OutOfStationController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `GetByUser` | `GET /api/outofstation/user/{userId}` | User ke Out of Station periods deta hai. | [Resident / Visitor Dashboard][dashboard] |
| `Create` | `POST /api/outofstation` | Selected dates ke liye service pause ya alternate coverage period save karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `Respond` | `POST /api/outofstation/respond` | Assigned alternate ka coverage request par jawab save karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `Cancel` | `DELETE /api/outofstation/{id}` | User ka Out of Station period cancel karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `GetDelegations` | `GET /api/outofstation/delegations/{userId:int}` | User ki alternate-coverage assignments aur decisions list karta hai. | [Resident / Visitor Dashboard][dashboard] |

- [Resident Out of Station][oos] aur [Visitor Schedule][vs] apne portal se dashboard ke save aur cancel callbacks use karte hain. Coverage response [Resident Notifications][rn] aur [Visitor Notifications][vn] se aata hai.

## PaymentController

Backend source [PaymentController.cs](Controllers/PaymentController.cs). Route alias `/api/payment` bhi available hai.

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `GetMonthlyPayment` | `GET /api/payments/subscription/{subscriptionId}` | Billing month ki attendance aur rate ke mutabiq total payment deta hai. | [Resident Home Deliveries / Service Detail][rd], [Visitor's Resident Record Detail][record] |
| `ConfirmPayment` | `POST /api/payments/confirm` | Provider confirmation flow se outstanding payment confirm karta hai. | — |
| `GetUnpaidSummary` | `GET /api/payments/subscription/{subscriptionId}/unpaid` | Outstanding balance aur payment request status deta hai. | [Shared Subscription Payments][pay] |
| `RequestPayment` | `POST /api/payments/request` | Provider ka payment amount aur request status save karta hai. | [Shared Subscription Payments][pay] |
| `ResidentPay` | `POST /api/payments/resident-pay` | Resident ki payment report confirmation ke liye save karta hai. | [Shared Subscription Payments][pay] |
| `ProviderConfirm` | `POST /api/payments/provider-confirm` | Provider ka payment receive ya reject karne ka action save karta hai. | [Shared Subscription Payments][pay] |
| `GetMonthlyBreakdown` | `GET /api/payments/subscription/{subscriptionId}/breakdown` | Month ki date-wise attendance aur product totals ka breakdown deta hai. | — |

- Payment panel [Resident Service Detail][rd] aur [Visitor's Resident Record Detail][record] mein render hota hai.

## ProjectClockController

Backend source [ProjectClockController.cs](Controllers/ProjectClockController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `GetClock` | `GET /api/project-clock` | Current project date/time aur clock mode deta hai. | [Project Clock Sync][clocksync] |
| `SetClock` | `PUT /project-clock/settings` | Local settings se simulated time set ya normal clock restore karta hai. | [Project Clock Control][clockctl] |

- [Root Layout][layout] clock sync mount karta hai. [Landing Page][landing] aur [Dashboard Shell][shell] clock control render karte hain.

## ServiceController

Backend source [ServiceController.cs](Controllers/ServiceController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `Create` | `POST /api/service` | Service entry create karta hai. | — |
| `GetAll` | `GET /api/service` | Services list karta hai. | — |
| `GetById` | `GET /api/service/{id}` | Service ID se ek entry deta hai. | — |
| `Update` | `PUT /api/service/{id}` | Service ka naam update karta hai. | — |
| `Delete` | `DELETE /api/service/{id}` | Service entry delete karta hai. | — |

## ServiceProviderController

Backend source [ServiceProviderController.cs](Controllers/ServiceProviderController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `Create` | `POST /api/serviceprovider` | User ke liye service provider profile create karta hai. | — |
| `GetAll` | `GET /api/serviceprovider` | Provider profiles list karta hai. | — |
| `GetById` | `GET /api/serviceprovider/{id}` | Provider ID se profile deta hai. | [Shared Edit Profile][edit] |
| `GetByUserId` | `GET /api/serviceprovider/user/{userId}` | User ID se provider profile, service aur radius deta hai. | [Resident / Visitor Dashboard][dashboard], [Shared Edit Profile][edit], [Unified Signup][signup], [Visitor Portal][visitor] |
| `GetByServiceId` | `GET /api/serviceprovider/service/{serviceId}` | Service ID se providers list karta hai. | — |
| `GetNearby` | `GET /api/serviceprovider/nearby/{userId}` | User ki location se selected service ke nearby providers dhoondta hai. | — |
| `Update` | `PUT /api/serviceprovider/{userId}` | Provider ki service aur radius update karta hai. | — |
| `UpdateServiceSettings` | `PUT /api/serviceprovider/{userId}/service-settings` | Provider ki service settings update karta hai. | — |
| `Delete` | `DELETE /api/serviceprovider/{id}` | Provider profile delete karta hai. | — |
| `FindProvider` | `POST /api/serviceprovider/find-provider`, `POST /api/residents/find-provider`, `POST /api/serviceprovider/search`, `GET /api/serviceprovider/find-provider`, `GET /api/residents/find-provider` | Service, location aur availability ke mutabiq matching providers search karta hai. | [Resident Request Service][req] |
| `RateProvider` | `POST /api/serviceprovider/rate` | Subscription se linked provider rating aur review save karta hai. | — |

- [Shared Edit Profile][edit] provider settings ko `UserController.UpdateFullProfile` ke zariye bhi save karta hai.

## ServiceRequestController

Backend source [ServiceRequestController.cs](Controllers/ServiceRequestController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| [`AcceptRequest`](Controllers/ServiceRequestController.AcceptAndHelpers.cs) | `POST /api/servicerequest/{requestId}/accept` | Provider ki acceptance process karke subscription banata hai. | [Visitor Portal][visitor] |
| `CreateServiceRequest` | `POST /api/servicerequest`, `POST /api/servicerequest/create`, `POST /api/residents/service-request` | Resident ki new service request validate aur save karta hai. | [Resident Request Service][req] |
| `GetByProvider` | `GET /api/servicerequest/provider/{providerId}` | Provider ki incoming service requests list karta hai. | [Visitor Portal][visitor] |
| `GetByResident` | `GET /api/servicerequest/resident/{residentId}` | Resident ki service requests list karta hai. | — |
| `RejectRequest` | `POST /api/servicerequest/{requestId}/reject` | Provider ki taraf se service request reject karta hai. | [Visitor Portal][visitor] |

- [Visitor Notifications][vn] ke Accept aur Reject buttons request [Visitor Portal][visitor] ke through bhejte hain.

## ShiftController

Backend source [ShiftController.cs](Controllers/ShiftController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `Create` | `POST /api/shift` | Provider ke liye availability shift create karta hai. | [Unified Signup][signup], [Shared Edit Profile][edit] |
| `GetAll` | `GET /api/shift` | Shifts list karta hai. | — |
| `GetById` | `GET /api/shift/{id}` | Shift ID se ek shift deta hai. | — |
| `GetByProviderId` | `GET /api/shift/provider/{providerId}` | Provider ki shifts list karta hai. | [Visitor Portal][visitor], [Shared Edit Profile][edit] |
| `Update` | `PUT /api/shift/{id}` | Shift ki timing aur days update karta hai. | [Shared Edit Profile][edit] |
| `Delete` | `DELETE /api/shift/{id}` | Shift remove karta hai. | [Shared Edit Profile][edit] |

## SubscriptionController

Backend source [SubscriptionController.cs](Controllers/SubscriptionController.cs). Route alias `/api/subscription` bhi available hai.

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `GetById` | `GET /api/subscriptions/{id}` | Ek subscription ki details aur related data deta hai. | [Shared Subscription Payments][pay] |
| `GetByResident` | `GET /api/subscriptions/resident/{residentId}` | Resident ki subscriptions list karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `GetByProvider` | `GET /api/subscriptions/provider/{providerId}` | Provider ki subscriptions list karta hai. | [Resident / Visitor Dashboard][dashboard] |
| `Create` | `POST /api/subscriptions` | Subscription create karta hai. | — |
| `UpdateStatus` | `PUT /api/subscriptions/{id}/status` | Subscription ka status update karta hai. | — |
| `Cancel` | `POST /api/subscriptions/{id}/cancel` | Subscription cancel karne ki conditions check karke cancellation process karta hai. | [Shared Subscription Payments][pay] |
| `UpdatePlan` | `PUT /api/subscriptions/{id}/plan` | Subscription ke products, rate aur schedule update karta hai. | — |
| `RequestPlanChange` | `POST /api/subscriptions/{id}/plan/request` | Subscription plan ke product ya rate change ki request save karta hai. | — |
| `RespondToPlanChange` | `POST /api/subscriptions/{id}/plan/respond` | Plan change ka provider response ya counter offer save karta hai. | — |

- [Resident Portal][resident] aur [Visitor Portal][visitor] dashboard se subscription lists lete hain. Cancellation shared payment panel mein hai.

## SubscriptionresController

Backend source [SubscriptionresController.cs](Controllers/SubscriptionresController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `Getsubres` | `GET /api/subscriptionres/Getsubres/{id}` | Resident ki subscriptions, schedule, visit times, rate, products, status aur resident/provider names deta hai. | — |

## TestController

Backend source [TestController.cs](Controllers/TestController.cs).

| Action | HTTP route | Kaam | Frontend API caller |
| --- | --- | --- | --- |
| `Get` | `GET /api/test` | Backend connectivity test ke liye simple success response deta hai. | — |

- Frontend ki Users List ka `/test` URL `UserController.GetAll` call karta hai.

## Frontend files se controller lookup

| Frontend API file | Screen ya feature | Controllers |
| --- | --- | --- |
| [`app/test/page.jsx`][test] | Users List (`/test`) | [UserController](#usercontroller) |
| [`global/components/DashboardPage/DashboardPage.jsx`][dashboard] | Resident / Visitor Dashboard | [UserController](#usercontroller), [AddressController](#addresscontroller), [AlternateController](#alternatecontroller), [AttendanceController](#attendancecontroller), [NotificationController](#notificationcontroller), [OutOfStationController](#outofstationcontroller), [ServiceProviderController](#serviceprovidercontroller), [SubscriptionController](#subscriptioncontroller) |
| [`global/components/EditProfile/EditProfile.jsx`][edit] | Shared Edit Profile | [UserController](#usercontroller), [AddressController](#addresscontroller), [CatalogController](#catalogcontroller), [ServiceProviderController](#serviceprovidercontroller), [ShiftController](#shiftcontroller) |
| [`app/auth/components/signup/UnifiedSignup.jsx`][signup] | Unified Signup | [AuthController](#authcontroller), [CatalogController](#catalogcontroller), [ServiceProviderController](#serviceprovidercontroller), [ShiftController](#shiftcontroller) |
| [`app/auth/components/login/UnifiedLogin.jsx`][login] | Unified Login | [AuthController](#authcontroller) |
| [`app/visitor/page.jsx`][visitor] | Visitor Portal | [ServiceProviderController](#serviceprovidercontroller), [ServiceRequestController](#servicerequestcontroller), [ShiftController](#shiftcontroller) |
| [`app/visitor/components/VisitorHome/VisitorHome.jsx`][vh] | Visitor Home | [AttendanceController](#attendancecontroller) |
| [`app/resident/home/ResidentHomeDeliveries.jsx`][rd] | Resident Home Deliveries / Service Detail | [AttendanceController](#attendancecontroller), [PaymentController](#paymentcontroller) |
| [`app/visitor/components/ResidentRecordDetail/ResidentRecordDetail.jsx`][record] | Visitor's Resident Record Detail | [AttendanceController](#attendancecontroller), [PaymentController](#paymentcontroller) |
| [`app/resident/new-request/RequestService.jsx`][req] | Resident Request Service | [CatalogController](#catalogcontroller), [ServiceProviderController](#serviceprovidercontroller), [ServiceRequestController](#servicerequestcontroller) |
| [`global/components/SubscriptionPayments/SubscriptionPayments.jsx`][pay] | Shared Subscription Payments | [PaymentController](#paymentcontroller), [SubscriptionController](#subscriptioncontroller) |
| [`global/components/ProjectClockSync/ProjectClockSync.jsx`][clocksync] | Project Clock Sync | [ProjectClockController](#projectclockcontroller) |
| [`global/components/ProjectClockControl/ProjectClockControl.jsx`][clockctl] | Project Clock Control | [ProjectClockController](#projectclockcontroller) |

[test]: ../../smart-visitor-next/src/app/test/page.jsx
[dashboard]: ../../smart-visitor-next/src/global/components/DashboardPage/DashboardPage.jsx
[edit]: ../../smart-visitor-next/src/global/components/EditProfile/EditProfile.jsx
[rp]: ../../smart-visitor-next/src/app/resident/profile/ResidentProfile.jsx
[vp]: ../../smart-visitor-next/src/app/visitor/components/VisitorProfile/VisitorProfile.jsx
[signup]: ../../smart-visitor-next/src/app/auth/components/signup/UnifiedSignup.jsx
[login]: ../../smart-visitor-next/src/app/auth/components/login/UnifiedLogin.jsx
[visitor]: ../../smart-visitor-next/src/app/visitor/page.jsx
[resident]: ../../smart-visitor-next/src/app/resident/page.jsx
[vh]: ../../smart-visitor-next/src/app/visitor/components/VisitorHome/VisitorHome.jsx
[rd]: ../../smart-visitor-next/src/app/resident/home/ResidentHomeDeliveries.jsx
[record]: ../../smart-visitor-next/src/app/visitor/components/ResidentRecordDetail/ResidentRecordDetail.jsx
[rn]: ../../smart-visitor-next/src/app/resident/notification/ResidentNotifications.jsx
[vn]: ../../smart-visitor-next/src/app/visitor/components/VisitorNotifications/VisitorNotifications.jsx
[oos]: ../../smart-visitor-next/src/app/resident/out-of-station/OutOfStation.jsx
[vs]: ../../smart-visitor-next/src/app/visitor/components/VisitorSchedule/VisitorSchedule.jsx
[req]: ../../smart-visitor-next/src/app/resident/new-request/RequestService.jsx
[pay]: ../../smart-visitor-next/src/global/components/SubscriptionPayments/SubscriptionPayments.jsx
[clocksync]: ../../smart-visitor-next/src/global/components/ProjectClockSync/ProjectClockSync.jsx
[clockctl]: ../../smart-visitor-next/src/global/components/ProjectClockControl/ProjectClockControl.jsx
[layout]: ../../smart-visitor-next/src/app/layout.jsx
[landing]: ../../smart-visitor-next/src/app/page.jsx
[shell]: ../../smart-visitor-next/src/global/components/DashboardShell/DashboardShell.jsx
[vm]: ../../smart-visitor-next/src/app/visitor/components/VisitorMap/VisitorMap.jsx
