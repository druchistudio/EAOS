import React, { useEffect, useId, useState } from "react";
import { Button, ErrorMessage, Input, Label } from "@eaos/ui";
import { PASSWORD_RULE, passwordAccepted } from "./passwordPolicy";
import "./login-kit.css";

export type LoginScreen =
  | "sign-in"
  | "change-password"
  | "forced-password-change"
  | "forgot-password"
  | "password-reset"
  | "otp"
  | "disabled"
  | "locked"
  | "invalid-credentials"
  | "password-expired"
  | "session-expired"
  | "error"
  | "offline";

export interface LoginBranding {
  applicationName: string;
  helpUrl?: string;
  legalUrl?: string;
  description?: string;
  features?: readonly string[];
  eyebrow?: string;
  headline?: string;
}

export interface LoginResult {
  status: "authenticated" | "password-change-required" | "rejected" | "locked" | "disabled" | "expired" | "offline" | "error";
  message?: string;
}

export interface LoginClient {
  signIn(username: string, password: string): Promise<LoginResult>;
  changePassword(currentPassword: string, nextPassword: string): Promise<LoginResult>;
  requestRecovery(username: string): Promise<void>;
  resetPassword(username: string, token: string, nextPassword: string): Promise<void>;
  signOut(): Promise<void>;
  startOtp?(contact: string): Promise<string>;
  verifyOtp?(contact: string, code: string): Promise<LoginResult>;
}

export interface LoginMethods {
  password?: boolean;
  otp?: boolean;
}

export function LoginKit({
  branding,
  client,
  methods,
  initialScreen = "sign-in",
  resetToken = "",
  onAuthenticated
}: {
  branding: LoginBranding;
  client: LoginClient;
  methods?: LoginMethods;
  initialScreen?: LoginScreen;
  resetToken?: string;
  onAuthenticated?: () => void;
}) {
  const passwordEnabled = methods?.password ?? true;
  const otpEnabled = methods?.otp ?? false;
  const [screen, setScreen] = useState<LoginScreen>(passwordEnabled ? initialScreen : "otp");
  const titleId = useId();
  const usernameId = useId();
  const passwordId = useId();
  const nextId = useId();
  const tokenId = useId();
  const contactId = useId();
  const codeId = useId();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [nextPassword, setNextPassword] = useState("");
  const [token, setToken] = useState(resetToken);
  const [contact, setContact] = useState("");
  const [code, setCode] = useState("");
  const [otpStep, setOtpStep] = useState<"contact" | "code">("contact");
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [reveal, setReveal] = useState(false);
  const [seconds, setSeconds] = useState(30);

  useEffect(() => {
    setScreen(passwordEnabled ? initialScreen : "otp");
  }, [initialScreen, passwordEnabled]);

  useEffect(() => {
    if (screen !== "otp" || otpStep !== "code") return;
    setSeconds(30);
    const timer = window.setInterval(() => setSeconds((current) => (current > 0 ? current - 1 : 0)), 1000);
    return () => window.clearInterval(timer);
  }, [screen, otpStep, statusMessage]);

  function show(result: LoginResult) {
    if (result.status === "authenticated") {
      onAuthenticated?.();
      return;
    }
    if (result.status === "password-change-required") {
      setScreen("forced-password-change");
      setError(null);
      return;
    }
    if (result.status === "rejected") setScreen("invalid-credentials");
    else if (result.status === "locked") setScreen("locked");
    else if (result.status === "disabled") setScreen("disabled");
    else if (result.status === "expired") setScreen("session-expired");
    else if (result.status === "offline") setScreen("offline");
    else setScreen("error");
    setError(result.message ?? messageFor(result.status));
  }

  async function submitSignIn() {
    setBusy(true);
    setError(null);
    try {
      show(await client.signIn(username.trim(), password));
    } catch (reason) {
      setScreen("error");
      setError(reason instanceof Error ? reason.message : "Authentication failed.");
    } finally {
      setBusy(false);
    }
  }

  async function submitChange(forced: boolean) {
    if (!passwordAccepted(nextPassword)) {
      setError(PASSWORD_RULE);
      return;
    }
    setBusy(true);
    setError(null);
    try {
      show(await client.changePassword(password, nextPassword));
      if (!forced) setScreen("sign-in");
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "The password could not be changed.");
    } finally {
      setBusy(false);
    }
  }

  async function submitRecovery() {
    setBusy(true);
    setError(null);
    try {
      await client.requestRecovery(username.trim());
      setStatusMessage("If the account can be recovered, instructions will be sent.");
    } catch (reason) {
      setScreen("error");
      setError(reason instanceof Error ? reason.message : "Password recovery is unavailable.");
    } finally {
      setBusy(false);
    }
  }

  async function submitReset() {
    if (!passwordAccepted(nextPassword)) {
      setError(PASSWORD_RULE);
      return;
    }
    setBusy(true);
    setError(null);
    try {
      await client.resetPassword(username.trim(), token.trim(), nextPassword);
      setStatusMessage("The password has been reset. Sign in with the new password.");
      setScreen("sign-in");
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "The password could not be reset.");
    } finally {
      setBusy(false);
    }
  }

  async function submitContact() {
    setBusy(true);
    setError(null);
    try {
      const message = await client.startOtp?.(contact.trim());
      setStatusMessage(message ?? "If this contact is registered, a verification code has been sent.");
      setOtpStep("code");
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Network unavailable.");
    } finally {
      setBusy(false);
    }
  }

  async function submitCode() {
    setBusy(true);
    setError(null);
    try {
      const result = await client.verifyOtp?.(contact.trim(), code.trim());
      if (result) show(result);
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Network unavailable.");
    } finally {
      setBusy(false);
    }
  }

  const title = titleFor(screen, branding.applicationName);
  const notice = screen === "disabled" || screen === "locked" || screen === "invalid-credentials" || screen === "password-expired" || screen === "session-expired" || screen === "error" || screen === "offline"
    ? error ?? messageFor(screen)
    : error;

  return (
    <main className="eaos-login-shell">
      <aside className="eaos-login-overview" aria-label={`${branding.applicationName} overview`}>
        <div className="eaos-login-brand">
          <span className="eaos-login-brand-mark" aria-hidden="true">E</span>
          <span>{branding.applicationName}</span>
        </div>
        <div className="eaos-login-overview-copy">
          <p className="eaos-login-eyebrow">{branding.eyebrow ?? "YOUR WORKSPACE. ONE PLATFORM."}</p>
          <h2>{branding.headline ?? "Your work, connected in one place."}</h2>
          <p className="eaos-login-description">{branding.description ?? `Welcome to ${branding.applicationName}. Sign in to continue to your secure workspace.`}</p>
          <ul className="eaos-login-features">
            {(branding.features ?? ["A unified, secure workspace", "Tools designed for your daily operations", "Connected workflows across your organisation"]).map((feature) => (
              <li key={feature}><span aria-hidden="true">✓</span>{feature}</li>
            ))}
          </ul>
        </div>
        <p className="eaos-login-footnote">Secure access powered by EAOS</p>
      </aside>
      <section className="eaos-login-panel" aria-labelledby={titleId}>
        <div className="eaos-login-card">
          <div className="eaos-login-mobile-brand">{branding.applicationName}</div>
          <div className="eaos-login-heading">
            <p className="eaos-login-eyebrow">{screen === "sign-in" || screen === "invalid-credentials" ? "WELCOME BACK" : branding.applicationName}</p>
            <h1 id={titleId}>{title}</h1>
        {screen === "otp" ? <p>Enter your registered email address or mobile number to find your organization.</p> : null}
        {screen === "forced-password-change" || screen === "password-expired" ? <p>A password change is required before this application can be used.</p> : null}
      </div>
      {notice ? <ErrorMessage errors={notice} /> : null}
      {statusMessage && screen !== "sign-in" ? <p role="status">{statusMessage}</p> : null}
      {screen === "otp" && otpEnabled ? (
        otpStep === "contact" ? (
          <form onSubmit={(event) => { event.preventDefault(); void submitContact(); }}>
            <Label htmlFor={contactId} required>Email address or mobile number</Label>
            <Input id={contactId} value={contact} autoComplete="username" autoFocus inputMode="email" invalid={error !== null} onValueChange={setContact} />
            <Button type="submit" disabled={busy}>{busy ? "Checking…" : "Continue"}</Button>
          </form>
        ) : (
          <form onSubmit={(event) => { event.preventDefault(); void submitCode(); }}>
            <Label htmlFor={codeId} required>Verification code</Label>
            <Input id={codeId} value={code} inputMode="numeric" autoComplete="one-time-code" autoFocus maxLength={6} invalid={error !== null} onValueChange={setCode} />
            <Button type="submit" disabled={busy}>{busy ? "Verifying…" : "Verify"}</Button>
            <Button type="button" variant="outline" disabled={busy || seconds > 0} onClick={() => void submitContact()}>
              {seconds > 0 ? `Resend code in ${seconds}s` : "Resend code"}
            </Button>
          </form>
        )
      ) : null}
      {(screen === "sign-in" || screen === "invalid-credentials") && passwordEnabled ? (
        <form onSubmit={(event) => { event.preventDefault(); void submitSignIn(); }}>
          <Label htmlFor={usernameId} required>Username</Label>
          <Input id={usernameId} value={username} autoComplete="username" autoFocus onValueChange={setUsername} />
          <Label htmlFor={passwordId} required>Password</Label>
          <Input id={passwordId} type={reveal ? "text" : "password"} value={password} autoComplete="current-password" onValueChange={setPassword} />
          <Button type="button" variant="ghost" onClick={() => setReveal((current) => !current)}>{reveal ? "Hide password" : "Show password"}</Button>
          <p>{PASSWORD_RULE}</p>
          <Button type="submit" disabled={busy}>{busy ? "Signing in…" : "Sign in"}</Button>
          <Button type="button" variant="ghost" onClick={() => { setScreen("forgot-password"); setError(null); }}>Forgot password</Button>
          {otpEnabled ? <Button type="button" variant="outline" onClick={() => setScreen("otp")}>Use a verification code</Button> : null}
        </form>
      ) : null}
      {(screen === "change-password" || screen === "forced-password-change") ? (
        <form onSubmit={(event) => { event.preventDefault(); void submitChange(screen === "forced-password-change"); }}>
          <Label htmlFor={passwordId} required>Current password</Label>
          <Input id={passwordId} type="password" value={password} autoComplete="current-password" onValueChange={setPassword} />
          <Label htmlFor={nextId} required>New password</Label>
          <Input id={nextId} type="password" value={nextPassword} autoComplete="new-password" invalid={error === PASSWORD_RULE} describedBy={`${nextId}-rule`} onValueChange={setNextPassword} />
          <p id={`${nextId}-rule`}>{PASSWORD_RULE}</p>
          <Button type="submit" disabled={busy}>Change password</Button>
          <Button type="button" variant="outline" onClick={() => { void client.signOut().then(() => { setScreen("sign-in"); setPassword(""); setNextPassword(""); setError(null); }); }}>Sign out</Button>
        </form>
      ) : null}
      {screen === "forgot-password" ? (
        <form onSubmit={(event) => { event.preventDefault(); void submitRecovery(); }}>
          <Label htmlFor={usernameId} required>Username</Label>
          <Input id={usernameId} value={username} autoComplete="username" onValueChange={setUsername} />
          <Button type="submit" disabled={busy}>Send reset instructions</Button>
          {statusMessage ? <p role="status">{statusMessage}</p> : null}
          <Button type="button" variant="ghost" onClick={() => setScreen("sign-in")}>Back to sign in</Button>
        </form>
      ) : null}
      {screen === "password-reset" ? (
        <form onSubmit={(event) => { event.preventDefault(); void submitReset(); }}>
          <Label htmlFor={usernameId} required>Username</Label>
          <Input id={usernameId} value={username} autoComplete="username" onValueChange={setUsername} />
          <Label htmlFor={tokenId} required>Reset token</Label>
          <Input id={tokenId} value={token} autoComplete="one-time-code" onValueChange={setToken} />
          <Label htmlFor={nextId} required>New password</Label>
          <Input id={nextId} type="password" value={nextPassword} autoComplete="new-password" onValueChange={setNextPassword} />
          <p>{PASSWORD_RULE}</p>
          <Button type="submit" disabled={busy}>Reset password</Button>
        </form>
      ) : null}
      {(screen === "disabled" || screen === "locked" || screen === "session-expired" || screen === "password-expired" || screen === "error" || screen === "offline") && passwordEnabled ? (
        <Button type="button" onClick={() => { setScreen("sign-in"); setError(null); }}>Back to sign in</Button>
      ) : null}
      {branding.helpUrl ? <a href={branding.helpUrl}>Help</a> : null}
      {branding.legalUrl ? <a href={branding.legalUrl}>Legal</a> : null}
        </div>
      </section>
    </main>
  );
}

function titleFor(screen: LoginScreen, applicationName: string): string {
  switch (screen) {
    case "otp": return `Welcome to ${applicationName}`;
    case "change-password": return "Change password";
    case "forced-password-change": return "Change your password";
    case "forgot-password": return "Forgot password";
    case "password-reset": return "Reset password";
    case "disabled": return "Account disabled";
    case "locked": return "Account locked";
    case "invalid-credentials": return `Sign in to ${applicationName}`;
    case "password-expired": return "Password change required";
    case "session-expired": return "Session expired";
    case "error": return "Authentication error";
    case "offline": return "Network unavailable";
    default: return `Sign in to ${applicationName}`;
  }
}

function messageFor(status: string): string {
  switch (status) {
    case "rejected":
    case "invalid-credentials": return "The username or password is not valid.";
    case "locked": return "This account is locked.";
    case "disabled": return "This account is disabled.";
    case "expired":
    case "session-expired": return "The session has expired. Sign in again.";
    case "password-expired": return "A password change is required before this application can be used.";
    case "offline": return "The application could not reach EAOS. Check the connection and try again.";
    default: return "Authentication failed.";
  }
}
