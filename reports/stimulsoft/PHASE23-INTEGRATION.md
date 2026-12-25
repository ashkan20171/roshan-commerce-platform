# Stimulsoft Accounting Reports — Phase 23

## Data endpoints

Use the authenticated JSON endpoints as the source for Stimulsoft report data:

- `GET /api/admin/accounting/trial-balance?from=YYYY-MM-DD&to=YYYY-MM-DD`
- `GET /api/admin/accounting/income-statement?from=YYYY-MM-DD&to=YYYY-MM-DD`
- `GET /api/admin/accounting/balance-sheet?to=YYYY-MM-DD`
- `GET /api/admin/accounting/journal-entries?from=YYYY-MM-DD&to=YYYY-MM-DD`
- `GET /api/admin/accounting/periods`

## Suggested report dictionary

| Data source | Fields |
|---|---|
| TrialBalance | accountId, code, name, accountType, debitBalance, creditBalance |
| IncomeStatement | revenue[], expenses[], totalRevenue, totalExpense, netIncome, currency |
| BalanceSheet | assets[], liabilities[], equity[], currentProfit, totalAssets, totalLiabilities, totalEquity, isBalanced |
| JournalEntries | id, entryNumber, entryDate, description, sourceType, sourceReference, debit, credit, postedAtUtc |

## Recommended report templates

1. Trial Balance — grouped by account type, debit/credit totals and balance check.
2. Income Statement — revenue, contra-revenue, expenses and net result.
3. Balance Sheet — assets, liabilities, equity and accounting equation check.
4. Journal Register — chronological voucher list with source references.

The repository exposes secured, structured data endpoints suitable for Stimulsoft REST/JSON data sources. The proprietary Stimulsoft runtime and `.mrt` templates are not bundled because no Stimulsoft package/license configuration was supplied. Add the licensed package and approved templates in the deployment environment before enabling server-side report rendering.
