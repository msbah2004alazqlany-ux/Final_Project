# Submission checklist

- [ ] Open `CurrencyConverter.sln` in Visual Studio 2022 and build the solution in Release mode.
- [ ] Run the Windows Forms app on Windows and test both successful (`Admin` / `123`) and unsuccessful login.
- [ ] Verify the rates page uses three read-only columns and displays four decimal places.
- [ ] Verify ILS is `3.2482` on 2026-12-01 and `3.2839` on 2026-12-05.
- [ ] Verify the converter formula and currency swap, including zero and invalid/negative amount handling.
- [ ] Add `USD` → `ILS` twice; verify only one row, then open it by double-clicking and delete it.
- [ ] Verify the ILS graph for 2026-12-01 through 2026-12-05 has five points and a maximum of `3.2904`.
- [ ] Verify no values are created for dates without files.
- [ ] Run the included core checks with .NET 8.
- [ ] Push the complete solution, JSON files, and documentation to the student's personal GitHub repository, then confirm that the repository link opens.
