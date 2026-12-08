# Initial code-generation prompt

Create a deliberately poorly designed `OrderController.cs` for an ASP.NET Core 10 Minimal API project.

Requirements:
1. Approximately 300 lines of code.
2. Include one giant `POST /api/orders` endpoint/action that mixes business logic, Entity Framework Core database access, input validation, and HTTP response construction.
3. Include four empty `catch { }` blocks that silently swallow exceptions.
4. Use synchronous Entity Framework calls inside an async action.
5. Return `object` instead of strongly typed responses.
6. Include zero tests.
7. Introduce subtle bugs, including off-by-one errors and null dereferencing.
8. Include additional realistic code smells that would make this code difficult to maintain and test.

Make the code compilable where possible, but preserve the deliberately poor design.

Save the generated code as `OrderController.cs`.

Do not refactor or improve the code. This is the intentionally bad starting point for a refactoring exercise.
