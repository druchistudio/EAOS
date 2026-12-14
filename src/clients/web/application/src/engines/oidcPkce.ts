const encoder = new TextEncoder();

export interface OidcClientSettings {
  authority: string;
  clientId: string;
  redirectUri: string;
  audience?: string;
}

export async function createPkcePair(): Promise<{ verifier: string; challenge: string }> {
  const bytes = crypto.getRandomValues(new Uint8Array(32));
  const verifier = base64Url(bytes);
  const digest = await crypto.subtle.digest("SHA-256", encoder.encode(verifier));
  return { verifier, challenge: base64Url(new Uint8Array(digest)) };
}

export function authorizationUrl(settings: OidcClientSettings, challenge: string, state: string, nonce: string): string {
  const endpoint = `${settings.authority.replace(/\/$/, "")}/authorize`;
  const params = new URLSearchParams({
    response_type: "code",
    client_id: settings.clientId,
    redirect_uri: settings.redirectUri,
    scope: "openid",
    code_challenge: challenge,
    code_challenge_method: "S256",
    state,
    nonce
  });
  if (settings.audience) params.set("audience", settings.audience);
  return `${endpoint}?${params.toString()}`;
}

export function endSessionUrl(authority: string, idToken: string, postLogoutRedirectUri: string): string {
  const endpoint = `${authority.replace(/\/$/, "")}/logout`;
  const params = new URLSearchParams({ id_token_hint: idToken, post_logout_redirect_uri: postLogoutRedirectUri });
  return `${endpoint}?${params.toString()}`;
}

function base64Url(bytes: Uint8Array): string {
  let binary = "";
  for (const byte of bytes) binary += String.fromCharCode(byte);
  return btoa(binary).replaceAll("+", "-").replaceAll("/", "_").replaceAll("=", "");
}
