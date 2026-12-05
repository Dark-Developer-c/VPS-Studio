# DewVPS Studio 0.6.0

## Startup hotfix

- Fixed a startup crash in `UiLocalization` caused by duplicate Russian values when constructing the reverse translation dictionary.
- Disambiguated repeated Russian labels for command execution, terminal hints, and generic actions.
- Made reverse localization map construction tolerant of future duplicate translations by grouping values deterministically.
- Updated application and package version metadata to `0.6.0`.

No SSH profiles, saved credentials, editor preferences, or user data locations were changed.
