import { ArrowRight, Blocks, Brush, Globe2, Layers3, ShieldCheck, Sparkles } from "lucide-react";

export function StudioLandingPage({ onSignIn }: { onSignIn: () => void }) {
  return (
    <main className="min-h-screen bg-white text-slate-900">
      <header className="mx-auto flex max-w-7xl items-center justify-between px-6 py-5">
        <a href="/" className="flex items-center gap-3" aria-label="DruChi Studio home">
          <span className="grid h-10 w-10 place-items-center rounded-xl bg-slate-950 text-white"><Sparkles size={21} /></span>
          <span><strong className="block text-lg leading-tight">DruChi Studio</strong><small className="text-xs text-slate-500">Website creation platform</small></span>
        </a>
        <nav className="flex items-center gap-6 text-sm">
          <a className="hidden text-slate-600 hover:text-slate-950 sm:inline" href="#capabilities">Capabilities</a>
          <a className="hidden text-slate-600 hover:text-slate-950 sm:inline" href="#workflow">How it works</a>
          <button type="button" onClick={onSignIn} className="rounded-lg bg-slate-950 px-4 py-2.5 font-medium text-white hover:bg-slate-700">Sign in</button>
        </nav>
      </header>

      <section className="mx-auto grid max-w-7xl items-center gap-12 px-6 pb-20 pt-16 lg:grid-cols-[1.05fr_.95fr] lg:pt-24">
        <div>
          <div className="mb-6 inline-flex items-center gap-2 rounded-full border border-slate-200 px-3 py-1.5 text-xs font-semibold uppercase tracking-wider text-slate-600"><Sparkles size={14}/> Part of the EAOS platform</div>
          <h1 className="max-w-3xl text-5xl font-semibold leading-[1.08] tracking-tight sm:text-6xl">Create a website that grows with your business.</h1>
          <p className="mt-6 max-w-xl text-lg leading-8 text-slate-600">DruChi Studio brings visual website design, straightforward content editing and controlled publishing together in one workspace.</p>
          <div className="mt-8 flex flex-wrap gap-3">
            <button type="button" onClick={onSignIn} className="inline-flex items-center gap-2 rounded-lg bg-blue-700 px-5 py-3 font-medium text-white hover:bg-blue-800">Open Studio <ArrowRight size={17}/></button>
            <a href="#capabilities" className="rounded-lg border border-slate-300 px-5 py-3 font-medium text-slate-800 hover:bg-slate-50">Explore capabilities</a>
          </div>
          <p className="mt-5 text-sm text-slate-500">Designed for business teams, content editors and website designers.</p>
        </div>
        <div className="rounded-3xl border border-slate-200 bg-slate-50 p-5 shadow-sm sm:p-8">
          <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
            <div className="mb-5 flex items-center justify-between border-b border-slate-100 pb-4"><div><span className="text-xs font-semibold uppercase tracking-wider text-slate-400">Website workspace</span><h2 className="mt-1 text-lg font-semibold">Your website, in progress</h2></div><span className="rounded-full bg-emerald-50 px-3 py-1 text-xs font-medium text-emerald-700">Preview</span></div>
            <div className="grid gap-3 sm:grid-cols-[1fr_130px]">
              <div className="rounded-xl bg-slate-950 p-5 text-white"><span className="text-xs text-slate-300">PAGE CANVAS</span><div className="mt-5 h-2 w-2/3 rounded bg-white/80"/><div className="mt-3 h-2 w-5/6 rounded bg-white/30"/><div className="mt-6 h-8 w-24 rounded-md bg-blue-500"/></div>
              <div className="space-y-3"><div className="rounded-xl border border-slate-200 p-3"><Brush size={17}/><span className="mt-2 block text-xs font-medium">Visual design</span></div><div className="rounded-xl border border-slate-200 p-3"><Layers3 size={17}/><span className="mt-2 block text-xs font-medium">Page structure</span></div><div className="rounded-xl border border-slate-200 p-3"><Globe2 size={17}/><span className="mt-2 block text-xs font-medium">Publishing</span></div></div>
            </div>
            <div className="mt-4 flex items-center justify-between rounded-xl bg-slate-50 px-4 py-3 text-xs text-slate-500"><span>Draft → Review → Publish</span><ShieldCheck size={16}/></div>
          </div>
        </div>
      </section>

      <section id="capabilities" className="border-y border-slate-100 bg-slate-50 py-20">
        <div className="mx-auto max-w-7xl px-6"><div className="max-w-2xl"><p className="text-xs font-semibold uppercase tracking-widest text-blue-700">One connected workspace</p><h2 className="mt-3 text-3xl font-semibold tracking-tight">Everything needed to build and manage a public website.</h2></div>
          <div className="mt-10 grid gap-5 md:grid-cols-3">
            <article className="rounded-2xl border border-slate-200 bg-white p-6"><Brush className="text-blue-700"/><h3 className="mt-5 text-lg font-semibold">Visual Website Builder</h3><p className="mt-2 leading-7 text-slate-600">Compose responsive pages with reusable sections, blocks, visual treatments and interaction presets.</p></article>
            <article className="rounded-2xl border border-slate-200 bg-white p-6"><Blocks className="text-blue-700"/><h3 className="mt-5 text-lg font-semibold">Simple Content Editor</h3><p className="mt-2 leading-7 text-slate-600">Let business teams update structured page content without needing to work in a design canvas.</p></article>
            <article className="rounded-2xl border border-slate-200 bg-white p-6"><Globe2 className="text-blue-700"/><h3 className="mt-5 text-lg font-semibold">Managed publishing</h3><p className="mt-2 leading-7 text-slate-600">Manage drafts, reviews and published revisions with tenant-aware website hosting.</p></article>
          </div>
        </div>
      </section>

      <section id="workflow" className="mx-auto max-w-7xl px-6 py-20"><p className="text-xs font-semibold uppercase tracking-widest text-blue-700">A clear workflow</p><h2 className="mt-3 text-3xl font-semibold tracking-tight">From first page to published website.</h2><div className="mt-9 grid gap-6 md:grid-cols-3">{[{n:"01",t:"Design",d:"Build page structure and apply reusable visual treatments."},{n:"02",t:"Edit",d:"Create and maintain content through familiar editing experiences."},{n:"03",t:"Publish",d:"Review changes and publish an approved revision to the tenant website."}].map(x=><div key={x.n} className="border-t-2 border-slate-900 pt-4"><span className="text-sm text-slate-400">{x.n}</span><h3 className="mt-3 text-xl font-semibold">{x.t}</h3><p className="mt-2 leading-7 text-slate-600">{x.d}</p></div>)}</div></section>
      <footer className="border-t border-slate-200"><div className="mx-auto flex max-w-7xl flex-col gap-3 px-6 py-7 text-sm text-slate-500 sm:flex-row sm:items-center sm:justify-between"><span>© {new Date().getFullYear()} DruChi Studio · EAOS</span><button type="button" onClick={onSignIn} className="font-medium text-slate-800 hover:text-blue-700">Sign in to Studio</button></div></footer>
    </main>
  );
}
