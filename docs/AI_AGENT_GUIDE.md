# AI Agent Guide — JTECSOFT_STAMPING

## Source of truth and branch policy

Implementation branch: `feature/stamping-rename-first`.
Baseline V1: `955cbb86e94de8b320980c82a3a5a8072ecb05ff`.
Implementation commit at last handoff: `a8d117dd46e07303ba5e83bcfbe69a12935ec61d` (subsequent cleanup commits may advance this branch).

Do not merge to main or deploy production until the release gates in `14-implementation-todo.md` pass.

Read in this order:
1. README.md
2. 13-approved-architecture-and-decisions.md
3. 14-implementation-todo.md
4. Relevant focused documentation under docs/
5. Current branch HEAD, diff and working tree before editing.

## Approved decisions

- Keep V1 WinForms + .NET Framework 4.8.
- Timer1 = 100 ms, explicitly set at runtime and in Designer; intake is polled immediately at startup.
- Use Dapper with framework System.Data.SqlClient; do not upgrade to .NET 8 or Microsoft.Data.SqlClient.
- All application SQL writes must target jtecweb2; connection factory refuses any other Initial Catalog.
- SmartManagement is read-only and on the same SQL Server instance. Read only ID, TimeInput, MemberInput, NameMemberInput, NumberLot, CodeProduct, NumberCable, Machine.
- Match each record against latest TimeInput <= Record_st._date; ties choose greatest source ID; never match future status.
- If query succeeds but there is no matching status, retain the Soltec record and leave SVMetadataID + six SV values NULL. If query fails, preserve the file in InComplete and retry.
- Add seven nullable fields only to jtecweb2.dbo.temp_report_seltec_dap: SVMetadataID + six SV fields. Source ID is stored as bigint in the current implementation; verify the actual SmartManagement.ID type can convert to bigint before running migration.
- Machine value is Environment.MachineName and maps to existing target machine column. Do not add SVMachine.
- Only CSV UTF-8; one CSV per renamed binary file; no Excel.
- No writes to STOCKMANAGEMENT or DatabaseRepairPart. The old batch and direct loadDat paths are disabled.
- No schema/index changes to SmartManagement.

## Rename-first intake contract

Owner approved implementation under the operating assumption that Pro-Lite closes temp.bin after writing and creates a fresh temp.bin after the previous file is renamed.

- Watch the fixed path configured by path_soltec.
- Require at least two consecutive 100 ms polls with identical Length and LastWriteTimeUtc.
- Open a guard with FileShare.Delete (do not share Read/Write), recheck length and timestamp, then File.Move within the same folder/volume to a unique name containing timestamp, Machine and GUID token.
- Never delete or parse the file while it is named temp.bin.
- Queue renamed generations to a single background worker; process files in order.
- On app restart, recover renamed files and local InComplete files.
- If Pro-Lite continues writing into the renamed generation or does not recreate temp.bin, stop production rollout and change to a tested snapshot-copy/official export mechanism.
- 100 ms polling is not a mathematical guarantee against multiple rapid overwrites; the production soak test must compare generated generations and parsed records.

## Runtime and database setup

- Configure absolute paths in config.ini.
- Configure machine environment variable `JTEC_MAIN_DATABASE` with a connection string whose Initial Catalog is exactly `jtecweb2`; do not store the secret in Git/config/logs.
- Confirm the SmartManagement ID source type is numeric and convertible to bigint before DBA executes `docs/sql/001-add-seltec-metadata-columns.sql`.
- The migration is not run automatically by the app and has not been run as part of the code change.
- Use the golden Soltec .bin fixture to test parser output; no real fixture or Windows build has yet been run by this branch handoff.

## Mandatory release gates

1. Restore NuGet and build Debug/Release on Windows with .NET Framework 4.8 developer pack.
2. Test File.Move/rename on the actual Pro-Lite directory; verify Soltec recreates temp.bin and never writes to the renamed file.
3. Test 10–20 consecutive rename/recreate cycles and a burst while the worker is busy.
4. Verify target schema and source ID type; DBA/owner runs migration on jtecweb2.
5. Test parser against a valid fixture, invalid/truncated binary and CRC failures.
6. Test SQL rollback/idempotent retry, metadata tie-break and no-match NULL.
7. Test CSV and server archive retry after process restart.
8. Confirm no active SQL write points outside jtecweb2.
9. Owner/production operator approves deployment and rollback plan.

## Links

- Architecture and decisions: 13-approved-architecture-and-decisions.md
- Implementation TODO and release gates: 14-implementation-todo.md
- Configuration: 03-configuration.md
- Rename-first ingestion: 05-automatic-file-ingestion.md
- Binary parser: 06-soltec-binary-format.md
- Dapper/database: 07-database-and-data-access.md
- Migration (manual, jtecweb2 only): sql/001-add-seltec-metadata-columns.sql

**Current status:** code and documentation are committed to the feature branch. Windows Release build succeeded on GitHub Actions run `49240230990` at commit `e197087d95ba2b407510d0194e6133e27a842a91`. The Release artifact is `asyncDataSoltec-net48-release` (artifact ID `16728806754`). Debug build, real Pro-Lite rename/recreate behavior, source ID type/schema verification, migration execution and production soak test remain release gates.
