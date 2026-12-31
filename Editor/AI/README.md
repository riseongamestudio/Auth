# Auth setup AI contract

`RiseOn.Auth.Editor` registers provider `auth` and the typed mutation
`auth.google.profile-policy.set` through Core `ProviderRegistry`. This shares the
existing Editor assembly and its `ODIN_INSPECTOR_4_1` constraint. Existing Core and
Google Play Games references are reused; no assembly definition change is needed.

Use `IssueService.Collect(target, "auth", "all", includeInfo: true)` for diagnosis.
`NoTarget` collects Android and iOS. Other targets return no Auth issues.
Stable rules are `auth.setup.read-failed`, `auth.setup.invalid`,
`auth.setup.not-configured` and `auth.setup.profile-policy`. Messages are bounded
and do not copy vendor values, XML, SettingsIssue callbacks or exception messages.
The profile-policy information is target-specific and has build scope under the
existing Core scope rules. Include info to see a configured policy or absent
service. Absent Google service is informational for setup; production build
acceptance still belongs to the existing Auth build validator.

The action accepts exactly one required typed field:

```json
{"policy":"GoogleDefault"}
```

or:

```json
{"policy":"Defer"}
```

No policy is inferred or selected by a fix with omitted input. Unknown members,
integer enum values, null and missing fields are rejected by Core `ActionInput`.
There are no path, app ID, credential, serialized property or sign-in inputs. The
`auth.settings.create` creates the settings asset; its field is then set with `core.settings.set`.
Editor simulation has its own action, `auth.simulation.set`; see the main README. Vendor registration, missing/invalid manifests and iOS setup remain
external steps. Policy mutation requires configured matching Android IDs, a
valid existing manifest/policy and API 24+. It does not switch build targets.

Create a preview with `IssueService.Preview(id, json)`, review the returned fixed manifest
path and SHA-256 file changes, then apply the unmodified plan with
`IssueService.ApplyPlan(plan, plan.revision)`. Core binds the input/preparation
hash and global revision. Auth also binds the raw manifest byte hash, vendor app
ID and minimum SDK through a non-reversible preparation hash and rechecks them
before writing. Neither raw XML nor raw vendor values are put into the plan.

The action delegates to `AuthValidation.Apply` -> `AuthManifestEdit`, with the exact
expected manifest text. The owning `AuthProfilePolicy` changes only the profile
creation metadata; other manifest nodes are retained. The writer preserves its
existing Undo, temporary file, compare-before-replace and import behavior. An
explicit GoogleDefault removes a stored false/true override. Semantically
unchanged policy is `noOp` and preserves original bytes, including BOM/encoding.
Changed content uses the existing writer's UTF-8 serialization. Readback checks
policy, text and raw output hash. An observed write followed by an import failure
is `partialFailure` with `changed=true`; no result claims success without readback.

This policy controls automatic Google profile creation, not interactive sign-in.
Neither diagnosis nor this action calls AuthSdk, Connect, vendor setup windows,
package installation, network APIs or build/release APIs. Diagnosis cannot prove
remote console registration, account eligibility, signing, device sign-in or
macOS Game Center entitlements beyond the local owning validator's checks.

`AuthAiContractTests` exercises Core discovery, strict typed inputs, plan hashing,
snapshot/revision rejection, safe failure messages, apply/readback/noOp, iOS and
scope filtering using an in-memory backend. It performs no project/vendor writes
and restores the registry. Run this fixture serially in an isolated Editor test
host; it shares Core's global registry. Native Undo/import acceptance is a separate
Unity integration gate. Do not copy the packet's offline substitutes into Unity.

Simulation action `auth.simulation.set` accepts optional `accounts`, `signedIn`, and `nextConnection` with operation `Set` (the default). It changes the device fixture with Undo. In Play mode, `Reset` ends the session, `Answer` requires an explicit `outcome` other than `NoCallback`, and `Replay` repeats the last account event. These operations do not accept device fields. The preview/apply flow uses Core's exact-plan and mutation guards. Player sign-in choices come from the stand-in; injected native failures remain in `nextConnection`.
