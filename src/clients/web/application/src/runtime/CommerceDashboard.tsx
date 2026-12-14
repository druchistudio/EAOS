import type { RuntimeDashboard } from "../engines/api";

export function CommerceDashboard({
  status,
  error,
  dashboard
}: {
  status: "loading" | "ready" | "error";
  error?: string | null;
  dashboard: RuntimeDashboard | null;
}) {
  if (status === "loading") return <p role="status">Loading the commerce dashboard…</p>;
  if (status === "error") return <p className="notice error" role="alert">{error ?? "The dashboard could not be loaded."}</p>;
  if (!dashboard) return null;
  const cards = [
    ["Products", String(dashboard.productCount)],
    ["Stock value", dashboard.stockValue],
    ["Low stock", String(dashboard.lowStockCount)],
    ["Purchases", `${dashboard.purchaseCount} · ${dashboard.purchaseAmount}`],
    ["Sales", `${dashboard.salesCount} · ${dashboard.salesAmount}`]
  ];
  return (
    <section className="page-heading" data-screen="commerce-dashboard">
      <h1>DruChi Commerce</h1>
      <p>
        {dashboard.planName ? `${dashboard.planName}. ` : ""}
        {dashboard.valuationMethod ? `Inventory valuation is ${dashboard.valuationMethod}. ` : ""}
        Figures come from this application instance.
      </p>
      <div className="dashboard-grid">
        {cards.map(([label, value]) => (
          <article className="card" key={label}>
            <h2>{label}</h2>
            <p>{value}</p>
          </article>
        ))}
      </div>
      <h2>Recent activity</h2>
      {dashboard.recent.length === 0 ? <p>No purchases, sales, or stock movements have been posted.</p> : (
        <ul className="dashboard-list">
          {dashboard.recent.map((item, index) => (
            <li key={`${item.source}-${item.title}-${index}`}>{item.source}: {item.title}{item.detail ? ` · ${item.detail}` : ""}</li>
          ))}
        </ul>
      )}
    </section>
  );
}
