# Price Sign Verification MVP notes

## Included features

- Generic OIDC authorization-code-with-PKCE login from the SvelteKit frontend.
- Backend OIDC code redemption and local JWT app sessions.
- PostgreSQL-backed product, vendor, barcode, price, sign, verification, reprint, repair, and import audit tables.
- Repeatable Location XLSX, Price CSV, and Stock Amount Info imports.
- Mobile-first VERIFY workflow with large touch targets and search by SKU, barcode, product name, wildcard location, and range location.
- Automatic task generation from verification actions:
  - Missing Sign, Wrong Price, and Wrong Promotion Date create reprint requests.
  - Damaged Sign creates repair requests.
- Manual repair request entry and completion.
- Reprint filtering, selection, completion, and legacy `.xls` export.
- Export quantity splitting across workbook sheets with a maximum of 125 signs per sheet.

## Implementation details

- Location import treats area `D` as sign-bearing and ignores stock/staging areas by default.
- SKU/location pairs are unique sign assignments.
- Existing products only fill missing name, brand, and model fields during location import.
- Barcodes are stored as text. Vendor barcodes become primary when present.
- The export uses primary barcode first and falls back to a 9-character zero-padded SKU string.

## Deferred improvements

- Offline background sync queue.
- Photo binary upload/storage for repair requests.
- Bulk editing of sign types after first import.
- More granular handling of removed location assignments that still have signs.
