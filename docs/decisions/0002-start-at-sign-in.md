# Start the panel when the user signs in

The desktop panel needs an interactive Windows session. Start it at sign-in so it can restore its monitor, placement and pin setting. Hardware collection starts with the window.

An administrator installation places the executable and its libraries under Windows Program Files. It registers a visible Task Scheduler logon task for the installing account, using its interactive token at the highest available level. This allows CPU sensors and ETW to work at sign-in after the initial Windows consent prompt. The task action names the installed executable and has a fixed working directory. Credentials are not stored. Standard-user installations use a per-user Run entry and ordinary sensor permissions.

The dashboard offers a sign-in toggle. Upgrades preserve the selection and uninstall removes the registration. Both operating-system mechanisms are part of Windows. [Logon triggers](https://learn.microsoft.com/windows/win32/taskschd/logontrigger) and [Windows Run keys](https://learn.microsoft.com/windows/win32/setupapi/run-and-runonce-registry-keys)

## Delivery checks

1. Implement registration, removal and state inspection. Check the user, executable, run level and trigger.
2. Wire setup, settings and uninstall into the same logic. Test disable, reinstall with the option disabled, re-enable, launch through Windows, and uninstall.
3. Publish a new version while retaining the first release. Download the new release, verify its digest, install it, run the registered task and verify panel placement and live data.
