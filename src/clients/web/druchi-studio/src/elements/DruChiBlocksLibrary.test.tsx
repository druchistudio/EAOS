import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import DruChiBlocksLibrary from "./DruChiBlocksLibrary";

const elementAssetId = "1aa5dec8-103d-46ea-b814-87c0420fc3ef";
const elementVersionId = "ee8da9af-9394-46b1-94ef-78caef079052";

const samples = [
  { key: "manufacturing-hero-cta", name: "Manufacturing Hero CTA", industry: "Manufacturing", description: "Primary call to action for a manufacturing capability hero.", content: "Explore Capabilities", variant: "default", versionId: "4076cbd0-d646-46aa-a589-1815576fef06" },
  { key: "manufacturing-rfq-action", name: "Manufacturing RFQ Action", industry: "Manufacturing", description: "Request-for-quote action for engineered products and services.", content: "Request a Quote", variant: "secondary", versionId: "35bdfe28-7f6c-4248-af5d-a8850f858bf9" },
  { key: "retail-offer-action", name: "Retail Offer Action", industry: "Retail & Grocery", description: "Call to action for a featured retail offer.", content: "Shop This Offer", variant: "success", versionId: "1f0d9661-289d-472d-bcc8-aad8340b04d8" },
  { key: "retail-product-action", name: "Retail Product Action", industry: "Retail & Grocery", description: "Product detail and purchase action for a retail catalogue card.", content: "View Product", variant: "default", versionId: "af4090d6-20dc-4bf8-9e4e-0d5ad4012072" },
  { key: "healthcare-appointment-action", name: "Healthcare Appointment Action", industry: "Healthcare", description: "Appointment booking action for a clinic or specialist service.", content: "Book Appointment", variant: "default", versionId: "0f9b764b-fb86-4c1c-9e3d-c7714a97afd3" },
  { key: "hospitality-booking-action", name: "Hospitality Booking Action", industry: "Hospitality", description: "Room and experience reservation action for a hospitality website.", content: "Check Availability", variant: "default", versionId: "76f29587-dea7-40db-bf8b-d13d32aaf2ce" },
  { key: "education-enrolment-action", name: "Education Enrolment Action", industry: "Education", description: "Enrolment action for a course or learning programme.", content: "Enrol Now", variant: "default", versionId: "38792606-cee9-4c49-b93f-c2948bc94f04" },
  { key: "real-estate-enquiry-action", name: "Real Estate Enquiry Action", industry: "Real Estate", description: "Lead-generation action for a property listing or project.", content: "Enquire Now", variant: "outline", versionId: "676ed284-bf8b-4c7a-ad17-f79d866cc200" }
];

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}

function blockDocument(sample: (typeof samples)[number]) {
  return {
    schemaVersion: 1,
    display: { name: sample.name, category: sample.industry, description: sample.description },
    layout: { kind: "stack", gapToken: "space-2", responsive: { small: "stack", medium: "stack", large: "stack" } },
    slots: [{ id: "action", allowedChildTypes: ["Element"], minItems: 1, maxItems: 1 }],
    children: [{ slotId: "action", order: 0, element: { assetId: elementAssetId, versionId: elementVersionId }, propertyDefaults: { content: sample.content, variant: sample.variant, size: "md", disabled: false, type: "button" } }]
  };
}

function versionDto(sample: (typeof samples)[number], status: "Published" | "Draft" = "Published") {
  return {
    versionId: sample.versionId,
    assetType: "Block",
    assetKey: sample.key,
    version: "1.0.0",
    status,
    name: sample.name,
    description: sample.description,
    checksum: "ABC",
    schemaVersion: 1,
    compatibility: { runtimeMin: "1.0.1", runtimeMaxMajor: 1 },
    references: [{ assetType: "Element", assetKey: "studio-button", versionId: elementVersionId }],
    scope: status === "Published" ? { kind: "Platform", values: [] } : null,
    eTag: "\"etag\"",
    document: null
  };
}

function installCatalogueFetch(options?: { includeDraft?: boolean; fail?: boolean }) {
  vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
    const url = String(input);
    if (options?.fail) return json({ title: "Unavailable", detail: "Catalogue unavailable" }, 503);
    if (url.includes("/api/v1/admin-experience/assets?type=blocks")) {
      const items = samples.map(sample => ({
        assetType: "Block",
        assetKey: sample.key,
        name: sample.name,
        description: sample.description,
        versionCount: 1,
        latestPublished: options?.includeDraft && sample.key === "manufacturing-hero-cta" ? null : versionDto(sample),
        openDraft: options?.includeDraft && sample.key === "manufacturing-hero-cta" ? versionDto(sample, "Draft") : null,
        updatedAtUtc: "2026-12-26T20:42:58Z"
      }));
      return json({ items, total: items.length });
    }
    if (url.includes(`/api/v1/admin-experience/documents/${elementVersionId}`)) {
      return json({ versionId: elementVersionId, checksum: "EL", document: { schemaVersion: 1, exportId: "eaos.ui.Button", display: { name: "Button", category: "Actions" } } });
    }
    const sample = samples.find(item => url.includes(item.versionId));
    if (sample && url.includes("/documents/")) return json({ versionId: sample.versionId, checksum: "ABC", document: blockDocument(sample) });
    if (sample && url.includes("/versions/")) return json({ ...versionDto(sample, "Draft"), document: blockDocument(sample) });
    return json({ title: "Not found" }, 404);
  }));
}

describe("DruChi Blocks Library", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("renders published SMP Block records with names, industries, versions and composition previews", async () => {
    installCatalogueFetch();
    render(<DruChiBlocksLibrary />);
    expect(screen.getByRole("heading", { name: "Blocks Library" })).toBeTruthy();
    expect(await screen.findByRole("article", { name: "Manufacturing Hero CTA" })).toBeTruthy();
    expect(screen.getAllByRole("article")).toHaveLength(8);
    expect(screen.getByText("Primary call to action for a manufacturing capability hero.")).toBeTruthy();
    expect(screen.getAllByText("Published").length).toBeGreaterThan(0);
    expect((await screen.findAllByRole("button", { name: "Explore Capabilities" })).length).toBeGreaterThan(0);
  });

  it("filters catalogue Blocks by industry and search", async () => {
    installCatalogueFetch();
    render(<DruChiBlocksLibrary />);
    expect(await screen.findByRole("article", { name: "Retail Offer Action" })).toBeTruthy();
    fireEvent.change(screen.getByRole("combobox", { name: "Filter by industry" }), { target: { value: "Retail & Grocery" } });
    expect(screen.getByRole("article", { name: "Retail Offer Action" })).toBeTruthy();
    expect(screen.getByRole("article", { name: "Retail Product Action" })).toBeTruthy();
    expect(screen.queryByRole("article", { name: "Manufacturing Hero CTA" })).toBeNull();
    fireEvent.change(screen.getByRole("combobox", { name: "Filter by industry" }), { target: { value: "All Industries" } });
    fireEvent.change(screen.getByRole("textbox", { name: "Search blocks" }), { target: { value: "Healthcare" } });
    expect(screen.getByRole("article", { name: "Healthcare Appointment Action" })).toBeTruthy();
    expect(screen.queryByRole("article", { name: "Retail Offer Action" })).toBeNull();
  });

  it("distinguishes drafts from published Blocks and resolves pinned Element dependencies", async () => {
    installCatalogueFetch({ includeDraft: true });
    render(<DruChiBlocksLibrary />);
    expect(await screen.findByRole("article", { name: "Manufacturing Hero CTA" })).toBeTruthy();
    fireEvent.click(screen.getByRole("tab", { name: "Drafts" }));
    expect(screen.getByRole("article", { name: "Manufacturing Hero CTA" })).toBeTruthy();
    expect(screen.queryByRole("article", { name: "Retail Offer Action" })).toBeNull();
    fireEvent.click(screen.getByRole("tab", { name: "Dependencies" }));
    expect(await screen.findByText(new RegExp(elementVersionId))).toBeTruthy();
  });

  it("supports preview zoom, viewport and workspace controls", async () => {
    installCatalogueFetch();
    const { container } = render(<DruChiBlocksLibrary />);
    expect(await screen.findByRole("article", { name: "Manufacturing Hero CTA" })).toBeTruthy();
    const zoomValue = () => container.querySelector(".db-zoom-controls span")?.textContent;
    fireEvent.click(screen.getByRole("button", { name: "Zoom in" }));
    expect(zoomValue()).toBe("110%");
    fireEvent.click(screen.getByRole("button", { name: "Zoom out" }));
    expect(zoomValue()).toBe("100%");
    fireEvent.click(screen.getByRole("button", { name: "mobile preview" }));
    expect(screen.getByRole("button", { name: "mobile preview" }).getAttribute("aria-pressed")).toBe("true");
    fireEvent.click(screen.getByRole("button", { name: "Workspace Preview" }));
    expect(screen.getByRole("button", { name: "Exit Workspace Preview" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Exit Workspace Preview" }));
    expect(container.querySelector(".db-content")?.classList.contains("workspace-preview")).toBe(false);
  });

  it("shows a catalogue error instead of placeholder Block cards when SMP is unavailable", async () => {
    installCatalogueFetch({ fail: true });
    render(<DruChiBlocksLibrary />);
    expect(await screen.findByRole("alert")).toBeTruthy();
    expect(screen.queryByRole("article", { name: "Hero – Manufacturing" })).toBeNull();
    await waitFor(() => expect(screen.queryByRole("article", { name: "Manufacturing Hero CTA" })).toBeNull());
  });
});
