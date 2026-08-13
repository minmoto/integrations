# Minmo BTCPay Server API Key Lockdown Plugin

This plugin restricts account API keys and store Access Tokens in BTCPay Server.

Server admins can configure the allowed roles from:

```text
Server Settings -> API Key Lockdown
```

When enabled, users whose roles are not allowed are blocked from:

- `GET /account/apikeys`
- `GET /account/addapikey`
- `GET /api-keys/authorize`
- `POST /api-keys/authorize`
- `GET /stores/{storeId}/tokens`
- `GET /stores/{storeId}/tokens/create`
- `POST /stores/{storeId}/tokens/create`
- `POST /stores/{storeId}/tokens/apikey`
- `GET /stores/{storeId}/tokens/{tokenId}`
- `GET /stores/{storeId}/tokens/{tokenId}/revoke`
- `POST /stores/{storeId}/tokens/{tokenId}/revoke`
- `GET /api-tokens`
- `POST /api-tokens`
- `GET /api-access-request`
- `POST /api-access-request`
- `POST /api/v1/api-keys`
- `POST /api/v1/users/{idOrEmail}/api-keys`

The store Access Tokens page is fully locked down for disallowed users. Legacy
Bitpay-compatible access tokens, legacy store API key generation, pairing, token
display, and token revocation are included in the restriction.

## Development

Build from this directory with:

```bash
../scripts/build-plugin.sh Minmo.BTCPayServer.ApiKeyLockdown.Plugin
```

Package with BTCPay's plugin packer:

```bash
../scripts/pack-plugin.sh Minmo.BTCPayServer.ApiKeyLockdown.Plugin
```
