# ViewModels

The presentation logic for each screen, built on CommunityToolkit.Mvvm. [docs/architecture.md](../../docs/architecture.md#viewmodels) lists the view models.

- Target plain `net10.0`. Never reference WPF types, so the tests run on Linux.
- Reach Core through its interfaces, and reach Windows features through interfaces that the App implements.
- Use `[ObservableProperty]` and `[RelayCommand]` rather than hand-written change notification.
- Tests go in `tests/IcloudOrganizer.ViewModels.Tests` and use fakes for Core services.
