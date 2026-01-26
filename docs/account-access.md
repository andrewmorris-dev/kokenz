# Account Access Matrix

## Statuses

The application tracks account access status in `auth.AccountAccesses` and uses the value to gate features.

| Status | Sign in | Account management | Goals/chores |
| --- | --- | --- | --- |
| Active | Allowed | Allowed | Allowed |
| Pending (checkout required) | Allowed | Redirect to activation | Blocked |
| Suspended (payment failed/expired) | Allowed | Allowed (show banner) | Blocked |

## Current enforcement

- Sign-in allows `Active`, `Pending`, and `Suspended` accounts.
- Goal creation requires both a parent profile and an active account.
- Account pages redirect pending users to `/Account/Activate`.
- Account pages show a banner when access is suspended.

## Notes

- Pending access is intended to complete checkout before viewing account pages.
- Suspended access is intended to let users update billing.
- Feature gates should be enforced server-side as new features are added.
