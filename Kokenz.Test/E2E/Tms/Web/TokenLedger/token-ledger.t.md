# Web / Token Ledger
Tags: web, app, appkit, wallet, goals, chores, token-ledger, e2e
Meta: owner = web, area = wallet, feature = token-ledger

Notes:
- After authentication (web), you may be redirected to `/profiles` to select a profile and establish a device session.
- In the AppKit UI (`/app/*`), if no active profile is selected you will be prompted to choose one via `/app/profiles`.
- Chore approvals and trust-based completions credit tokens via outbox processing (eventual consistency). If a balance/ledger entry does not appear immediately, refresh after a short delay.

## S1 Happy Path
* C1 Parent approves a redemption with an override token charge
Tags: e2e, manual, happy-path, p0
Meta: automation = todo
    * As parent, create a goal with `TokenCost=100` and `RedemptionRequiresApproval=true`
    * As child, ensure wallet balance is >= 100 (earn tokens via chore or parent adjustment)
    * As child, redeem the goal
    * As parent, open pending redemptions in Wallet and approve it
    * Override the token charge from `100` to `80` and provide an override reason
    * Confirm redemption becomes Approved
    * Confirm wallet balance decreased by `80` and ledger shows a debit for the redemption

* C2 Child redeems an auto-approved goal and is debited immediately
Tags: e2e, manual, happy-path, p0
Meta: automation = todo
    * As parent, create a goal with `TokenCost=25` and `RedemptionRequiresApproval=false`
    * As child, ensure wallet balance is >= 25
    * As child, redeem the goal
    * Confirm the redemption is Approved (no pending approval required)
    * Confirm wallet balance decreased by `25` and ledger shows a debit

* C3 Approval-required chore completion credits tokens after parent approval
Tags: e2e, manual, happy-path, p0
Meta: automation = todo
    * As parent, create a chore assignment for a child:
        * Tokens = 10
        * Requires approval = true
        * Recurrence = Daily
        * Due/open window that allows completion "today"
    * As child, complete the chore occurrence
    * As parent, approve the pending occurrence
    * Confirm wallet balance increased by `10` and ledger shows a credit (may be eventual)

* C4 Trust-based chore completion credits tokens without approval
Tags: e2e, manual, happy-path, p1
Meta: automation = todo
    * As parent, create a chore assignment with `RequiresApproval=false`
    * As child, complete the chore occurrence
    * Confirm there is no pending approval created for the parent
    * Confirm wallet balance increased by the chore token amount (may be eventual)

## S2 Insufficient Balance / Overrides
* C5 Child redemption is blocked when balance is insufficient; parent can grant redemption anyway
Tags: e2e, manual, edge-case, p0
Meta: automation = todo
    * As parent, create a goal with `TokenCost=100` and `RedemptionRequiresApproval=true`
    * As child, ensure wallet balance is < 100
    * As child, attempt to redeem the goal and confirm it is blocked
    * As parent, use "Grant redemption" for the child
    * Confirm default charge is `min(goalCost, balance)`
    * Override the charge if desired and provide an override reason
    * Confirm wallet balance decreases by the charged amount and ledger shows a debit

## S3 Ledger Adjustments
* C6 Parent can grant and remove tokens via adjustments (positive and negative)
Tags: e2e, manual, happy-path, p0
Meta: automation = todo
    * As parent, open Wallet and select a child
    * Apply a `+15` adjustment with a reason
    * Apply a `-5` adjustment with a reason
    * Confirm ledger shows both adjustments and wallet balance reflects the net change

## S4 Recurrence / Idempotency / Windows
* C7 A chore occurrence cannot be completed twice (idempotent occurrence)
Tags: e2e, manual, edge-case, p1
Meta: automation = todo
    * As parent, create a "make bed" daily chore assignment
    * As child, complete today's occurrence
    * Attempt to complete the same occurrence again
    * Confirm the second completion is blocked and no duplicate token credit occurs

* C8 Chore completion respects open/close windows
Tags: e2e, manual, edge-case, p2
Meta: automation = todo
    * As parent, create a chore assignment with a narrow open/close window
    * As child, attempt completion outside the window and confirm it is blocked
    * As child, attempt completion within the window and confirm it succeeds
