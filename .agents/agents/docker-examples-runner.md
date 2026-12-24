# Docker Examples Runner Instructions

Instructions established for running the [examples/Docker/Readme.md](./Readme.md) test suites on Windows PowerShell 5.1.

## Scope

- **System Under Test (SUT) containers** on Docker network `calcnet`:
  - `webcalculator:latest` built from `tests\WebCalculator` (mapped to `8081:8080`)
  - `webcalculatorapi:latest` built from `tests\WebCalculatorApi` (mapped to `8080:8080`)
- **Test containers**:
  - `webcalculator.specs:latest` built from `examples\Docker\PlayWright.Specs` (executes `./net10.0/WebCalculator.Specs`)
  - `webcalculatorapi.specs:latest` built from `examples\Docker\HttpClient.Specs` (executes `./net10.0/WebCalculatorApi.Specs`)
- **Out of scope (not executed here)**: Host-side `dotnet test` runs outside Docker.

## Constraints

- **Keep in sync with `Readme.md`**: Before running, check whether [Readme.md](./Readme.md) has changed (for example, a port number or project name changed, or new steps were added). If it has changed, suggest adapting `docker-runner.md` to match.
- **Sandbox / Docker daemon & SUT smoke check access**: Docker CLI commands cannot run inside the default sandbox (`Access is denied` on `.docker` config/certificates under the user's home directory, plus no network access). The mandatory SUT smoke check (`localhost:8081` and `localhost:8080`) also needs `BypassSandbox: true` to reach the Docker-mapped ports on the host. Check whether the user has already granted access in the chat to run commands outside the sandbox (`BypassSandbox: true`); if not, ask for permission before running them.
- **Shell syntax**: Commands target Windows PowerShell 5.1 (`;` and `$LASTEXITCODE` checks instead of `&&`/`||`, `Push-Location`/`Pop-Location`, and `${PWD}` for volume mounts).
- **Non-interactive container execution**: Both test Dockerfiles define `ENTRYPOINT ["bash"]`. Omit `-it` and pass `-c "./net10.0/<TestExecutable>"` to `docker run`.
- **Report volume mounts**: Test binaries and `reqnroll.json` execute under `/app/net10.0/`, so relative `outputFilePath` settings resolve under `/app/net10.0/`:
  - `examples\Docker\PlayWright.Specs\WebCalculator.Specs\reqnroll.json` sets `"outputFilePath": "report/reqnroll_report.html"` → mount `-v "${PWD}:/app/net10.0/report"`.
  - `examples\Docker\HttpClient.Specs\WebCalculatorApi.Specs\reqnroll.json` sets `"outputFilePath": "reports/reqnroll_report.html"` → mount `-v "${PWD}:/app/net10.0/reports"`.
- **Post-run report prompt**: After test execution, report verification, and Docker cleanup, prompt the user with a selection to either delete or keep both generated `reqnroll_report.html` files.

## Commands

### 1. Build and Start SUT Containers

```powershell
docker network create calcnet
Push-Location tests\WebCalculator
docker build . -t webcalculator:latest
if ($LASTEXITCODE -ne 0) { Pop-Location; exit $LASTEXITCODE }
docker run -d --name webcalculator --network calcnet -p 8081:8080 webcalculator:latest
$ec = $LASTEXITCODE
Pop-Location
if ($ec -ne 0) { exit $ec }

Push-Location tests\WebCalculatorApi
docker build . -t webcalculatorapi:latest
if ($LASTEXITCODE -ne 0) { Pop-Location; exit $LASTEXITCODE }
docker run -d --name webcalculatorapi --network calcnet -p 8080:8080 webcalculatorapi:latest
$ec = $LASTEXITCODE
Pop-Location
exit $ec
```

### 2. Mandatory SUT Smoke Check (Outside Sandbox)

```powershell
$ui = Invoke-WebRequest -Uri "http://localhost:8081" -UseBasicParsing
Write-Host "Web UI HTTP Status:" $ui.StatusCode
$api = Invoke-RestMethod -Uri "http://localhost:8080/api/calculation" -Method Post -ContentType "application/json" -Body '{ "firstNumber": 1, "secondNumber": 2, "mathOperation": "Add" }'
Write-Host "Web API Response:" ($api | ConvertTo-Json -Compress)
```

### 3. Build and Run `PlayWright.Specs`

```powershell
Push-Location examples\Docker\PlayWright.Specs
docker build . -t webcalculator.specs:latest
if ($LASTEXITCODE -ne 0) { Pop-Location; exit $LASTEXITCODE }
docker run --rm --name webcalculator.specs --network calcnet -v "${PWD}:/app/net10.0/report" webcalculator.specs:latest -c "./net10.0/WebCalculator.Specs"
$ec = $LASTEXITCODE
Pop-Location
exit $ec
```

### 4. Build and Run `HttpClient.Specs`

```powershell
Push-Location examples\Docker\HttpClient.Specs
docker build . -t webcalculatorapi.specs:latest
if ($LASTEXITCODE -ne 0) { Pop-Location; exit $LASTEXITCODE }
docker run --rm --name webcalculatorapi.specs --network calcnet -v "${PWD}:/app/net10.0/reports" webcalculatorapi.specs:latest -c "./net10.0/WebCalculatorApi.Specs"
$ec = $LASTEXITCODE
Pop-Location
exit $ec
```

### 5. Verify HTML Reports

```powershell
foreach ($p in @("examples\Docker\PlayWright.Specs\reqnroll_report.html", "examples\Docker\HttpClient.Specs\reqnroll_report.html")) {
    Write-Host "=== $p ==="
    if (Test-Path $p) {
        $c = Get-Content $p -Raw
        Write-Host "Exists: True, Size:" (Get-Item $p).Length
        $m = [regex]::Matches($c, '"status"\s*:\s*"([^"]+)"')
        $groups = $m | ForEach-Object { $_.Groups[1].Value } | Group-Object | ForEach-Object { "$($_.Name): $($_.Count)" }
        Write-Host "Statuses:" ($groups -join ", ")
        Write-Host "Has 'failed' status:" ($c -match '"status"\s*:\s*"failed"')
    } else {
        Write-Host "Exists: False"
    }
}
```

### 6. Clean Up Docker Resources

```powershell
docker rm -f webcalculatorapi webcalculator
docker rmi -f webcalculatorapi.specs webcalculator.specs webcalculatorapi webcalculator
docker network rm calcnet
docker system prune -f
```

### 7. Delete Report Files (When Confirmed by User)

```powershell
Remove-Item -Path "examples\Docker\PlayWright.Specs\reqnroll_report.html", "examples\Docker\HttpClient.Specs\reqnroll_report.html" -Force
Test-Path "examples\Docker\PlayWright.Specs\reqnroll_report.html"
Test-Path "examples\Docker\HttpClient.Specs\reqnroll_report.html"
```

## Pass / Fail Criteria

- Both `docker build` and `docker run` commands exit with code `0`.
- SUT smoke check returns HTTP `200` for `http://localhost:8081` and `result: 3` for `POST http://localhost:8080/api/calculation` (`1 + 2`, `Add`).
- Both test runners (`WebCalculator.Specs` and `WebCalculatorApi.Specs`) report `Errors: 0, Failed: 0, Skipped: 0, Not Run: 0` (4 tests each in the observed runs).
- Both `examples\Docker\PlayWright.Specs\reqnroll_report.html` and `examples\Docker\HttpClient.Specs\reqnroll_report.html` exist on the host after container exit and report `Has 'failed' status: False` (16 `PASSED` statuses each in the observed runs).

## Gaps to Fill In

1. **Report mount path alignment**: `PlayWright.Specs\WebCalculator.Specs\reqnroll.json` uses `report/reqnroll_report.html` while `HttpClient.Specs\WebCalculatorApi.Specs\reqnroll.json` uses `reports/reqnroll_report.html`, and both resolve under `/app/net10.0/` rather than `/app/reports`. Confirm whether you want to standardize both `reqnroll.json` files (e.g., `/app/reports/reqnroll_report.html` or `reports/reqnroll_report.html`) and update `Readme.md` to match.
2. **SUT readiness check**: Specify whether a wait/healthcheck is needed between `docker run -d` for the SUTs and starting the test containers.
3. **Host-side `dotnet test` scope**: Clarify whether "re-run all the tests" should remain scoped to these Docker example suites or also include solution-level `dotnet test` on the host.
4. **Report status checks**: Specify whether `reqnroll_report.html` verification should also fail on `skipped`, `pending`, or `undefined` statuses in addition to `failed`.
5. **Cleanup on failure**: Specify whether Docker containers/images/network should still be cleaned up if a build or test step fails (preserving logs vs. always cleaning up).
