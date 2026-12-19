# Contributing

Authors and reviewers follow the [RiseOn contribution rules](https://github.com/riseongamestudio/upm/blob/2b004f776245e3efb0ca7628f8d97dadb0a71fee/CONTRIBUTING.md), run the sandbox checks, and record release changes in CHANGELOG before publishing.

Run action-contract checks with .NET SDK 9.0.321 from the Auth repository: `dotnet run --project Tests~/ActionContracts/ActionContractChecks.csproj -c Release -- Auth Friend Leaderboard`. Roslyn checks action names across the source and documentation; mutation checks place the fault in a new file so the guard is exercised. Update FriendsActions and the documentation together.
