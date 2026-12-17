# Contributing

Authors and reviewers must follow the [RiseOn contribution rules](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/CONTRIBUTING.md), check the sandbox, and record changes in CHANGELOG before release.

Reviewers run the action contract checks from the Auth repository using .NET SDK 9.0.321: `dotnet run --project Tests~/ActionContracts/ActionContractChecks.csproj -c Release -- <Auth> <Friend> <Leaderboard>`. Use an isolated .NET environment as required by the tooling. Roslyn checks action names across C# source and documentation; mutation checks insert defects into new files to verify rejection. Maintainers must update FriendsActions and the corresponding documentation together.
