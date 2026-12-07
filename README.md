# Playwright .NET regression demo

A small C# automation project for a task board. Playwright and NUnit cover UI and HTTP API behavior. GitHub Actions builds the project, runs the suite, and publishes test results and browser traces.

The tests start a real ASP.NET Core app on an available localhost port. Data lives in memory for the duration of each run. There are no external test sites, real credentials, or database services. The demo authentication is scoped to this exercise.

## Run on Windows

From the repository root with the .NET 10 SDK and PowerShell 7 (`pwsh`):

```powershell
dotnet restore tests/Regression.Tests --locked-mode
dotnet build tests/Regression.Tests -c Release --no-restore
pwsh ./tests/Regression.Tests/bin/Release/net10.0/playwright.ps1 install chromium
$env:QA_ARTIFACTS_DIR = Join-Path (Get-Location) 'artifacts'
dotnet test tests/Regression.Tests -c Release --no-build --logger 'trx;LogFileName=regression.trx' --results-directory artifacts/results -- NUnit.NumberOfTestWorkers=3
```

On Linux, add `--with-deps` to the browser install command. On first use, restore and browser installation need network access.

```powershell
# Run only UI, API, or the small critical smoke set.
dotnet test tests/Regression.Tests -c Release --no-build --filter 'TestCategory=UI'
dotnet test tests/Regression.Tests -c Release --no-build --filter 'TestCategory=API'
dotnet test tests/Regression.Tests -c Release --no-build --filter 'TestCategory=Smoke'
```

To inspect the demo by hand, run `dotnet run --project src/DemoApp -- --urls http://127.0.0.1:5080`, then open `http://127.0.0.1:5080`. The demo credentials are `member` and `demo-password`. The test suite starts its own server and can be run independently of the manual session.

## What the nine cases cover

| Layer | Scenario | Expected evidence |
|---|---|---|
| UI | Sign in through the browser | An anonymous browser can submit the form and reach the task board |
| UI | Create a task in an authenticated context | The confirmation appears and the task is present on a fresh visit |
| API | Missing or invalid bearer token (two cases) | `401` and a `WWW-Authenticate: Bearer` challenge |
| API | Member and admin access to the same admin endpoint (two cases) | `403` for the member and `200` with a valid count for the admin |
| API | Create then fetch a task | `201`, a `Location` matching the returned ID, then `200` with the same ID, title, and status |
| API | Blank title | `400` and a field validation message |
| API | Unknown task ID | `404` |

## Framework walkthrough

| Location | Responsibility |
|---|---|
| `src/DemoApp/` | Small local product under test with a cookie login UI and a bearer-token API |
| `tests/Regression.Tests/Infrastructure/TestEnvironment.cs` | Starts the app and signs in once through a Playwright API request to capture the browser cookie in storage state |
| `tests/Regression.Tests/Ui/UiTestBase.cs` | Supplies the base URL, loads saved state when requested, and records a separate trace for each UI test |
| `tests/Regression.Tests/Pages/TaskBoard.cs` | Keeps the screen's locators and reusable interactions in one place |
| `tests/Regression.Tests/Ui/` | Independent login and authenticated task tests using Playwright's NUnit `PageTest` |
| `tests/Regression.Tests/Api/` | Direct HTTP checks with `IAPIRequestContext`. Each case closes its own client. |
| `.github/workflows/regression.yml` | CI workflow for pull requests, pushes to `main`, and manual runs |

The UI targets controls through accessible names and roles with `GetByLabel` and `GetByRole`. Actions wait for their required conditions and locator assertions retry within a timeout. The login test starts anonymous and exercises the login form. The task test loads the in-memory `StorageState` into a fresh context so it can focus on the task workflow. In a real suite, saved state can contain session cookies and should be treated like a credential.

The three NUnit fixtures are eligible to run concurrently under `ParallelScope.Self`, while cases within a fixture run sequentially. The workflow allows three NUnit workers. Each UI case gets its own browser context and mutations use unique task titles. The server uses a thread-safe collection and the tests avoid assertions about a shared exact row count. API tests run without launching a browser.

## GitHub Actions and Trace Viewer

Actions checks out the triggering revision, sets up .NET 10, restores locked packages, builds Release, installs the matching Chromium and Linux dependencies, and runs the same NUnit suite used locally. A failed test returns a failing job. The final step uploads TRX results and available browser traces even after a failure. This is a CI test workflow. A real deployment gate would also require the check in repository rules and connect it to a deployment workflow.

Open the run in the **Actions** tab and download **regression-evidence**. Extract it and open the task or login trace. Locally, when `QA_ARTIFACTS_DIR` is set as shown above:

```powershell
$trace = Get-ChildItem artifacts/traces -Filter 'AuthenticatedMember*.zip' | Select-Object -First 1
pwsh ./tests/Regression.Tests/bin/Release/net10.0/playwright.ps1 show-trace $trace.FullName
```

In Trace Viewer, select the **Add task** click, inspect its page snapshot and network request, then select the assertion or navigation that followed. Traces are recorded for successful runs as well so this demo has evidence on its first run. On an employer project, choose a trace policy that matches storage and data-handling requirements.

Further reading: [Playwright .NET test runners](https://playwright.dev/dotnet/docs/test-runners), [locators](https://playwright.dev/dotnet/docs/locators), [authentication](https://playwright.dev/dotnet/docs/auth), [API testing](https://playwright.dev/dotnet/docs/api-testing), [Trace Viewer](https://playwright.dev/dotnet/docs/trace-viewer-intro), [CI](https://playwright.dev/dotnet/docs/ci), and [HTTP status semantics](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.5).
