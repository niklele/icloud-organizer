# App UI Tests

These tests start the real app and drive it through UI Automation with FlaUI. [docs/testing.md](../../docs/testing.md#ui-tests) explains how to write one.

- Start the app with `AppSession.Start(...)`. It gives the app a temporary data folder and the fake place search, and it closes the app at the end.
- Find controls by AutomationId only, with `session.Find("Id")`.
- Save a screenshot with `session.Screenshot("name")` at each step that matters, so a reviewer can see the result.
- The tests need an unlocked desktop. On a locked desktop each test fails at once with a message that says so.
