# Local API controller integration tests

Import `sophieBeautyApi.postman_collection.json` and `local.postman_environment.json` into Postman, then select the **Sophie Beauty API - Local** environment.

The environment uses `http://localhost:5000` as requested. The project's HTTP launch profile currently uses port `5137`; to run the API on port `5000`, start it with the Development environment and the explicit URL:

```sh
ASPNETCORE_ENVIRONMENT=Development dotnet run --project sophieBeautyApi --no-launch-profile -- --urls http://localhost:5000
```

The application still needs its normal local configuration and secrets (including MongoDB and Stripe configuration) to start. Add the admin username and password to the local Postman environment's current values; the login request saves the returned JWT as `adminToken`. Do not commit populated credentials or exported environment files containing secrets.

The collection is grouped by controller. Use Postman's Collection Runner to run requests sequentially: start with **Admin Controller** to save a JWT, then run Category, Treatment, AvailabilitySlot, Booking, and CustomerReview workflows in order so generated IDs feed later requests.

Dates follow the API's mixed semantics: availability-slot `date` is a UK calendar date (`yyyy-MM-dd`) and is not converted; booking `appointmentDate` requests are UTC instants, which the server converts to Europe/London when checking availability. Booking responses are converted back to UK local time, so do not feed their returned `appointmentDate` straight back as a UTC request. The collection saves `testSlotDate` and reuses it on later runs to avoid silently advancing to another date; clear it only when you want a new test date.

Most requests are read-only or invalid-input checks. To run database workflows, set `runIntegrationTests` to `true`. The workflows create uniquely named category and treatment fixtures plus an availability slot. Use a disposable local database.

The Booking Controller workflow creates a Stripe PaymentIntent. Before enabling it, configure the API with a Stripe **test** secret key, set `stripeTestModeConfirmed` to `true`, and set `testEmail` to an inbox you control. The collection asserts that the API returns both a `pi_...` PaymentIntent ID and a client secret. It then tests valid/invalid treatment IDs, an out-of-hours booking, overlapping public/admin bookings, and admin reads/creation. Do not run these tests against production or a shared database.

The CustomerReview Controller folder checks public enabled-review reads, validation and admin authorization. Its write workflow is gated by `runIntegrationTests`; it creates a review fixture, checks admin listing and moderation, and saves `testReviewId` for the final Cleanup folder.

Review the `paymentIntentId` after the collection run. Only after you have finished checking the test intent, set `runCleanup` to `true` and run the final **Cleanup** folder. Cleanup requires a valid `adminToken` but does not require `runIntegrationTests` to remain enabled. Booking deletion sends cancellation emails to `testEmail`; the API does not cancel the Stripe PaymentIntent, so it remains in Stripe test mode for manual cleanup. If a run is interrupted, use the saved IDs in the environment to rerun cleanup. Any successful overlap request that indicates a server-side regression is also saved for cleanup.

The current `paymentController` has no active routes, and the webhook test only exercises malformed input; valid payment completion/webhook flows are left for deliberate manual testing. The existing .NET unit suite remains the place for isolated service-logic coverage.

The CustomerReview requests assert the intended API contract: admin review lists return arrays, submission returns a review ID, and moderation changes the enabled-review list. The current controller contains placeholder responses for some of these actions, and the review service/repository are not registered in `Program.cs` yet, so those requests will fail until the controller and dependency-injection registrations are completed.

One existing booking-rule gap is not asserted as a passing case: `bookingWithinAvailabilitySlot` checks that the booking starts inside a slot but does not check that its duration ends before the slot closes. The current unit tests explicitly expect a booking to exceed the slot end; confirm the intended rule before changing that behavior.
