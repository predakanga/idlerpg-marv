# CS-21: Extract `PasswordService`

**Severity:** Low
**Category:** Refactoring — separation of concerns
**Dependencies:** None

## Problem

Password hashing and verification logic (`HashPassword`, `VerifyPassword`,
`GenerateSalt`, `UnixCrypt`) lives inside `PlayerCommandHandlers` as
`internal static` methods. This is a cross-cutting security concern that
doesn't belong in a command handler. `AdminCommandHandlers.HandleChpass`
calls `PlayerCommandHandlers.HashPassword()` directly, creating a coupling
between the two handler classes.

## Required changes

### New files

#### `src/Security/PasswordService.cs`

Move the following methods from `PlayerCommandHandlers`:

- `HashPassword(string password) → string` — SHA-256 with salt.
- `VerifyPassword(string password, string storedHash) → bool` — supports
  both `$sha256$` and Unix crypt formats.
- `GenerateSalt() → string` — two random characters from the allowed set.
- `UnixCrypt(string password, string salt) → string` — delegates to
  `DESCrypt.Crypt`.

No interface needed — single implementation, no reason to swap. Class is
not static (it could be, but an instance is more consistent with the
direction of DI).

### `src/Handlers/PlayerCommandHandlers.cs`

- Remove the four methods listed above.
- Add `PasswordService` to the constructor.
- `HandleRegister` — replace `HashPassword(password)` with
  `_passwords.HashPassword(password)`.
- `HandleLogin` — replace `VerifyPassword(password, player.Pass)` with
  `_passwords.VerifyPassword(password, player.Pass)`.
- `HandleNewpass` — replace `HashPassword(ctx.Args[0])` with
  `_passwords.HashPassword(ctx.Args[0])`.

### `src/Handlers/AdminCommandHandlers.cs`

- Add `PasswordService` to the constructor.
- `HandleChpass` — replace `PlayerCommandHandlers.HashPassword(ctx.Args[1])`
  with `_passwords.HashPassword(ctx.Args[1])`.

### `src/DESCrypt.cs`

No changes. Remains as the P/Invoke wrapper consumed by `PasswordService`.

### `src/IdleRpgPlugin.cs`

Construct `PasswordService` and pass it to both handler classes.

### Tests

- Move `PlayerCommandHandlers` password-related tests (if any) to a new
  `tests/Security/PasswordServiceTests.cs`.
- Verify SHA-256 hash round-trip (hash then verify).
- Verify Unix crypt compatibility (verify against a known DES crypt hash).
- Verify that an unknown hash format fails verification.
