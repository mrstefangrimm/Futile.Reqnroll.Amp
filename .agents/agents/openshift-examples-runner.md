# OpenShift Examples Runner Instructions

Instructions established for running the [examples/OpenShift/Readme.md](../../examples/OpenShift/Readme.md) test suites on OpenShift Local (CRC) via the `openshift-local` MCP server (`OpenShiftMCP`).

## Scope

- **OpenShift Project / Namespace**: `futile-tests` (created at start, deleted at cleanup).
- **S2I ImageStreams & BuildConfigs** (Git source `https://github.com/mrstefangrimm/Futile.Reqnroll.Amp`, default `ref: main` unless patched):
  - `s2i-webcalculator` (`imagestream-s2i-webcalculator.yaml`, `buildconfig-s2i-webcalculator.yaml`)
  - `s2i-webcalculatorapi` (`imagestream-s2i-webcalculatorapi.yaml`, `buildconfig-s2i-webcalculatorapi.yaml`)
  - `s2i-webcalculator-spec` (`imagestream-s2i-webcalculator.spec.yaml`, `buildconfig-s2i-webcalculator.spec.yaml`, `completionDeadlineSeconds: 600`)
  - `s2i-webcalculatorapi-spec` (`imagestream-s2i-webcalculatorapi.spec.yaml`, `buildconfig-s2i-webcalculatorapi.spec.yaml`)
- **System Under Test (SUT) Deployments, Services, and Routes**:
  - `deployment-s2i-webcalculator.yaml` → `deployment/s2i-webcalculator`, `service/service-s2i-webcalculator`, `route/route-s2i-webcalculator` (`http://route-s2i-webcalculator.apps-crc.testing/`)
  - `deployment-s2i-webcalculatorapi.yaml` → `deployment/s2i-webcalculatorapi`, `service/service-s2i-webcalculatorapi`, `route/route-s2i-webcalculatorapi` (`http://route-s2i-webcalculatorapi.apps-crc.testing/`)
- **Test Jobs**:
  - `job-s2i-webcalculator.spec.yaml` → `configmap/webcalculator-spec-config`, `job/webcalculator-specs` (executes `WebCalculator.Specs`)
  - `job-s2i-webcalculatorapi.spec.yaml` → `configmap/webcalculatorapi-spec-config`, `job/webcalculatorapi-specs` (executes `WebCalculatorApi.Specs`)
- **Out of scope (not executed here)**: Host-side `dotnet test`, Docker-only runs (`examples/Docker/Readme.md`), manual OpenShift Web Console UI checks, and extracting `reqnroll_report.html` from job pods.

## Constraints

- **Keep in sync with `Readme.md`**: Before running, check whether [examples/OpenShift/Readme.md](../../examples/OpenShift/Readme.md) has changed. If it has changed, suggest adapting `openshift-examples-runner.md` to match.
- **Cluster verification & guardrails**: Always call `openshift_local_status` first to verify CRC VM and OpenShift are running and `oc` is logged in (e.g. `kubeadmin` at `https://api.crc.testing:6443`) before creating projects or applying manifests. Never modify or delete resources in `kube-system`, `openshift-*`, or `default`.
- **Relative paths (`cwd`)**: Pass `cwd` set to the `examples\OpenShift` directory when calling `openshift_local_oc` with `./*.yaml` manifest paths.
- **Git branch & clean/pushed state**: Before setting up builds, check `git status --short` and verify the selected branch has no unpushed local commits (e.g. `git rev-list --count @{u}..HEAD` is `0`). **Do not start** the run if there are uncommitted or unpushed local changes, because OpenShift S2I clones from `https://github.com/mrstefangrimm/Futile.Reqnroll.Amp`. Also list Git branches (`git branch -a`); if branches other than `main` exist, prompt the user to choose a branch, and if a branch other than `main` is chosen, apply the four `oc patch bc/...` commands from `Readme.md`.
- **Sequential S2I builds & timeouts**: Run builds one at a time to save CRC resources, without modifying `OpenShiftMCP`'s 2-minute (`120000` ms) default in `server.mjs`:
  - `s2i-webcalculator` and `s2i-webcalculatorapi`: run `oc start-build <name> --wait` with `timeoutMs: 150000`.
  - `s2i-webcalculator-spec` and `s2i-webcalculatorapi-spec`: start with `oc start-build <name>` **without** `--wait`, and poll `oc get builds` until `Complete` (avoids the 3-minute `3m0s` Antigravity MCP client per-call RPC deadline).
- **Non-blocking job log collection**: Instead of `oc logs -f job/...`, wait for completion with `oc wait --for=condition=complete job/<name> --timeout=120s` and then fetch `oc logs job/<name>`.
- **Mandatory SUT smoke check & sandbox**: Terminal commands run in a network-isolated sandbox by default, so HTTP checks against `*.apps-crc.testing` must run with `BypassSandbox: true` (with user approval). Running Step 6 (Web UI and Web API smoke checks) is **mandatory** before starting the spec jobs. On Windows PowerShell 5.1, use `Invoke-RestMethod` for the JSON `POST` check to avoid `curl.exe` quote-escaping issues.
- **Cleanup on failure**: Always delete `futile-tests` (`oc delete project futile-tests`) at the end of a run—even if a build, smoke check, or test job fails—after capturing any relevant failure logs.

## Commands

### 1. Verify Cluster and Create Project

- Call `openshift_local_status` (MCP).
- Call `openshift_local_oc` with:
  - `args`: `["new-project", "futile-tests"]`

### 2. Apply ImageStreams and BuildConfigs

Call `openshift_local_oc` with `namespace: "futile-tests"` and `cwd: "<repo>\examples\OpenShift"` for each file:

- `["apply", "-f", "./imagestream-s2i-webcalculator.yaml"]`
- `["apply", "-f", "./imagestream-s2i-webcalculatorapi.yaml"]`
- `["apply", "-f", "./imagestream-s2i-webcalculator.spec.yaml"]`
- `["apply", "-f", "./imagestream-s2i-webcalculatorapi.spec.yaml"]`
- `["apply", "-f", "./buildconfig-s2i-webcalculator.yaml"]`
- `["apply", "-f", "./buildconfig-s2i-webcalculatorapi.yaml"]`
- `["apply", "-f", "./buildconfig-s2i-webcalculator.spec.yaml"]`
- `["apply", "-f", "./buildconfig-s2i-webcalculatorapi.spec.yaml"]`

### 3. Optional: Switch Git Branch (When User Selects `ref != main`)

Call `openshift_local_oc` with `namespace: "futile-tests"` for each BuildConfig:

- `["patch", "bc/s2i-webcalculator", "--type=merge", "-p", "{\"spec\":{\"source\":{\"git\":{\"ref\":\"<branch>\"}}}}"]`
- `["patch", "bc/s2i-webcalculatorapi", "--type=merge", "-p", "{\"spec\":{\"source\":{\"git\":{\"ref\":\"<branch>\"}}}}"]`
- `["patch", "bc/s2i-webcalculator-spec", "--type=merge", "-p", "{\"spec\":{\"source\":{\"git\":{\"ref\":\"<branch>\"}}}}"]`
- `["patch", "bc/s2i-webcalculatorapi-spec", "--type=merge", "-p", "{\"spec\":{\"source\":{\"git\":{\"ref\":\"<branch>\"}}}}"]`

### 4. Run S2I Builds Sequentially

1. `openshift_local_oc` (`namespace: "futile-tests"`, `timeoutMs: 150000`): `["start-build", "s2i-webcalculator", "--wait"]`
2. `openshift_local_oc` (`namespace: "futile-tests"`, `timeoutMs: 150000`): `["start-build", "s2i-webcalculatorapi", "--wait"]`
3. `openshift_local_oc` (`namespace: "futile-tests"`): `["start-build", "s2i-webcalculator-spec"]` → poll `["get", "builds"]` until `s2i-webcalculator-spec-1` is `Complete`.
4. `openshift_local_oc` (`namespace: "futile-tests"`): `["start-build", "s2i-webcalculatorapi-spec"]` → poll `["get", "builds"]` until `s2i-webcalculatorapi-spec-1` is `Complete`.

### 5. Deploy SUTs and Wait for Rollout

Call `openshift_local_oc` with `namespace: "futile-tests"` and `cwd: "<repo>\examples\OpenShift"`:

- `["apply", "-f", "./deployment-s2i-webcalculator.yaml"]`
- `["apply", "-f", "./deployment-s2i-webcalculatorapi.yaml"]`
- `["rollout", "status", "deployment/s2i-webcalculator", "--timeout=120s"]`
- `["rollout", "status", "deployment/s2i-webcalculatorapi", "--timeout=120s"]`

### 6. Mandatory Smoke Test: Web UI and Web API Routes (Outside Sandbox)

```powershell
curl.exe -s -o NUL -w "%{http_code}" http://route-s2i-webcalculator.apps-crc.testing/
Invoke-RestMethod -Method Post -Uri http://route-s2i-webcalculatorapi.apps-crc.testing/api/calculation -ContentType "application/json" -Body '{ "firstNumber": 1, "secondNumber": 2, "mathOperation": "Add" }'
```

### 7. Run Spec Jobs and Collect Logs

Call `openshift_local_oc` with `namespace: "futile-tests"` and `cwd: "<repo>\examples\OpenShift"`:

- `["apply", "-f", "./job-s2i-webcalculator.spec.yaml"]`
- `["wait", "--for=condition=complete", "job/webcalculator-specs", "--timeout=120s"]`
- `["logs", "job/webcalculator-specs"]`
- `["apply", "-f", "./job-s2i-webcalculatorapi.spec.yaml"]`
- `["wait", "--for=condition=complete", "job/webcalculatorapi-specs", "--timeout=120s"]`
- `["logs", "job/webcalculatorapi-specs"]`

### 8. Clean Up Project (Always Run, Including on Failure)

Call `openshift_local_oc`:

- `["delete", "project", "futile-tests"]`

## Pass / Fail Criteria

- `openshift_local_status` reports CRC VM and OpenShift running and `oc` authenticated.
- All 4 S2I builds reach `STATUS: Complete`.
- Both SUT deployments (`deployment/s2i-webcalculator` and `deployment/s2i-webcalculatorapi`) roll out cleanly.
- Web UI route returns HTTP `200`, and Web API `POST /api/calculation` (`1 + 2`, `Add`) returns `result: 3`.
- Both `job/webcalculator-specs` and `job/webcalculatorapi-specs` meet condition `complete` and log `Errors: 0, Failed: 0, Skipped: 0, Not Run: 0` (4 tests each in the observed runs).
- `oc delete project futile-tests` exits `0`.

## Gaps to Fill In

1. **Test job wait vs. polling**: Step 7 currently uses `oc wait --for=condition=complete --timeout=120s` (both jobs finished in under 40s). Specify whether to switch test jobs to polling if future suites exceed 2–3 minutes.
