# Theme ownership and publishing

Decision D9 still applies. AppConfiguration stays platform-owned. `CK_AppConfiguration_PlatformOwner` is unchanged. The builder does not accept a tenant id from the browser.

EAOS global themes are stored in the Admin Theme Catalogue. See `EAOS-THEME-CATALOGUE.md`. The catalogue uses the trusted development platform owner. Tenant-owned themes remain blocked because the repository still has no trusted tenant context. A browser tenant id is rejected with 501. Publish and Archive operate on that EAOS-owned catalogue when the SaaS Management API is available. While the API is unavailable, the designer keeps the session draft and leaves Publish and Archive disabled.

The public CMS path is unchanged. It still does not receive Theme Builder drafts. A published Visual Treatment document remains the treatment document it already was. Published Theme Definition versions are catalogue versions, not Visual Treatment documents.
