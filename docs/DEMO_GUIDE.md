# Demonstration guide

## Before class

Start API and Web using the [setup commands](../README.md). Check both health endpoints, then sign in to verify database access. Use dedicated demonstration accounts. Keep tokens, saved passwords and the secrets manager off the projector. Open separate browser profiles for Developer and Admin.

## Suggested walkthrough

1. Open the Developer dashboard. Point out counts, recent activity and live connection state. Switch between Sapphire Glass and Midnight Royal, reload and check the preference. Select an avatar under Profile.
2. Create a demonstration project. Register https://httpbin.org/status/200 as a GET endpoint with expected status 200. Keep scheduled monitoring disabled unless needed. Run the test and compare status and elapsed time in History.
3. Review Test Cases and the monitoring interval. Explain that the latency threshold can flag a slow success. Show an existing failed demonstration run to avoid unnecessary AI work.
4. Open its incident, then the diagnostic and cited knowledge. Explain what the response establishes and which causes still require logs. Show the approved document in Knowledge.
5. Show the notification badge, follow a report link and mark a demonstration notification read. With two sessions for the same demo user, observe updates. A different Developer should see only their own items.
6. In Admin, filter users, show summary cards and reports, inspect knowledge and demonstrate restricted navigation. Leave roles and index contents unchanged.
7. On an available native device, sync online, disconnect and open saved results. Confirm write controls stay disabled. Reconnect before logging out.

If the network fails, use the [screenshot gallery](PROJECT_FEATURES.md) and identify the fixture data explicitly. Use the [testing report](TESTING_REPORT.md) for measured evidence and limits. A screenshot cannot establish a live event or an authenticated write.
