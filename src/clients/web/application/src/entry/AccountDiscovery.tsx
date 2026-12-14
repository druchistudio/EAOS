import { LoginKit, type LoginClient } from "@eaos/identity-ui-kit";
import { beginDiscovery, LaunchApiError, verifyDiscovery } from "./discoveryApi";
import { contactError } from "./productIdentity";

export function AccountDiscovery({
  productName,
  hostUrl,
  clientId,
  fetchImpl,
  onAuthenticated
}: {
  productName: string;
  hostUrl: string;
  clientId: string;
  fetchImpl?: typeof fetch;
  resendSeconds?: number;
  onAuthenticated: () => void;
}) {
  const client: LoginClient = {
    signIn: async () => ({ status: "rejected", message: "Username sign-in is not used by this installation." }),
    changePassword: async () => ({ status: "rejected" }),
    requestRecovery: async () => undefined,
    resetPassword: async () => undefined,
    signOut: async () => undefined,
    startOtp: async (contact) => {
      const invalid = contactError(contact);
      if (invalid) throw new Error(invalid);
      try {
        const result = await beginDiscovery(hostUrl, fetchImpl, contact.trim(), clientId);
        return result.message;
      } catch (reason) {
        throw new Error(reason instanceof LaunchApiError ? reason.message : "Network unavailable.");
      }
    },
    verifyOtp: async (contact, code) => {
      if (!/^\d{6}$/.test(code.trim())) throw new Error("Enter the 6-digit verification code.");
      try {
        await verifyDiscovery(hostUrl, fetchImpl, contact.trim(), code.trim(), clientId);
      } catch (reason) {
        throw new Error(reason instanceof LaunchApiError ? reason.message : "Network unavailable.");
      }
      onAuthenticated();
      return { status: "authenticated" };
    }
  };
  return <LoginKit branding={{ applicationName: productName }} client={client} methods={{ otp: true, password: false }} />;
}
