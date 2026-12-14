export interface InstalledProduct {
  clientId: string;
  applicationCode: string;
  name: string;
}

const installed: Record<string, InstalledProduct> = {
  "druchi-commerce-desktop": { clientId: "druchi-commerce-desktop", applicationCode: "commerce", name: "DruChi Commerce" },
  "druchi-commerce-mobile": { clientId: "druchi-commerce-mobile", applicationCode: "commerce", name: "DruChi Commerce" },
  "druchi-academic-desktop": { clientId: "druchi-academic-desktop", applicationCode: "academy", name: "DruChi Academic" },
  "druchi-academic-mobile": { clientId: "druchi-academic-mobile", applicationCode: "academy", name: "DruChi Academic" }
};

export function installedProduct(clientId: string): InstalledProduct {
  return installed[clientId] ?? { clientId, applicationCode: "", name: "This application" };
}

export function productName(applicationCode: string): string {
  if (applicationCode === "commerce") return "DruChi Commerce";
  if (applicationCode === "academy") return "DruChi Academic";
  if (applicationCode === "resort") return "DruChi Resort";
  if (applicationCode === "crm") return "DruChi CRM";
  if (applicationCode === "studio") return "DruChi Studio";
  return "EAOS application";
}

export function availabilityLabel(value: string): string {
  if (value === "available") return "Available";
  if (value === "provisioning") return "Provisioning";
  if (value === "suspended") return "Suspended";
  if (value === "recovery-required") return "Recovery required";
  if (value === "subscription-restricted") return "Subscription restricted";
  return "Unavailable";
}

export function contactError(value: string): string | null {
  const trimmed = value.trim();
  if (trimmed.length === 0) return "Enter your registered email address or mobile number.";
  if (trimmed.includes("@")) {
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(trimmed)) return "Enter a valid email address.";
    return null;
  }
  const compact = trimmed.replace(/[\s().-]/g, "");
  if (!compact.startsWith("+") && !compact.startsWith("00")) return "Enter the mobile number with its country calling code.";
  if (compact.replace(/\D/g, "").length < 8) return "Enter a valid mobile number.";
  return null;
}
