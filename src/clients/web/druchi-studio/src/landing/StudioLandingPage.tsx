import { ArrowRight, Blocks, Brush, Globe2, Layers3, ShieldCheck, Sparkles } from "lucide-react";

export function StudioLandingPage({ onSignIn }: { onSignIn: () => void }) {
  return (
    <main className="tw-min-h-screen tw-bg-white tw-text-slate-900">
      <header className="tw-mx-auto tw-flex tw-max-w-7xl tw-items-center tw-justify-between tw-px-6 tw-py-5">
        <a href="/" className="tw-flex tw-items-center tw-gap-3" aria-label="DruChi Studio home">
          <span className="tw-grid tw-h-10 tw-w-10 tw-place-items-center tw-rounded-xl tw-bg-slate-950 tw-text-white"><Sparkles size={21} /></span>
          <span><strong className="tw-block tw-text-lg tw-leading-tight">DruChi Studio</strong><small className="tw-text-xs tw-text-slate-500">Website creation platform</small></span>
        </a>
        <nav className="tw-flex tw-items-center tw-gap-6 tw-text-sm">
          <a className="tw-hidden tw-text-slate-600 tw-hover:tw-text-slate-950 tw-sm:tw-inline" href="#capabilities">Capabilities</a>
          <a className="tw-hidden tw-text-slate-600 tw-hover:tw-text-slate-950 tw-sm:tw-inline" href="#workflow">How it works</a>
          <button type="button" onClick={onSignIn} className="tw-rounded-lg tw-bg-slate-950 tw-px-4 tw-py-2.5 tw-font-medium tw-text-white tw-hover:tw-bg-slate-700">Sign in</button>
        </nav>
      </header>

      <section className="tw-mx-auto tw-grid tw-max-w-7xl tw-items-center tw-gap-12 tw-px-6 tw-pb-20 tw-pt-16 tw-lg:tw-grid-cols-[1.05fr_.95fr] tw-lg:tw-pt-24">
        <div>
          <div className="tw-mb-6 tw-inline-flex tw-items-center tw-gap-2 tw-rounded-full tw-border tw-border-slate-200 tw-px-3 tw-py-1.5 tw-text-xs tw-font-semibold tw-uppercase tw-tracking-wider tw-text-slate-600"><Sparkles size={14}/> Part of the EAOS platform</div>
          <h1 className="tw-max-w-3xl tw-text-5xl tw-font-semibold tw-leading-[1.08] tw-tracking-tight tw-sm:tw-text-6xl">Create a website that grows with your business.</h1>
          <p className="tw-mt-6 tw-max-w-xl tw-text-lg tw-leading-8 tw-text-slate-600">DruChi Studio brings visual website design, straightforward content editing and controlled publishing together in one workspace.</p>
          <div className="tw-mt-8 tw-flex tw-flex-wrap tw-gap-3">
            <button type="button" onClick={onSignIn} className="tw-inline-flex tw-items-center tw-gap-2 tw-rounded-lg tw-bg-blue-700 tw-px-5 tw-py-3 tw-font-medium tw-text-white tw-hover:tw-bg-blue-800">Open Studio <ArrowRight size={17}/></button>
            <a href="#capabilities" className="tw-rounded-lg tw-border tw-border-slate-300 tw-px-5 tw-py-3 tw-font-medium tw-text-slate-800 tw-hover:tw-bg-slate-50">Explore capabilities</a>
          </div>
          <p className="tw-mt-5 tw-text-sm tw-text-slate-500">Designed for business teams, content editors and website designers.</p>
        </div>
        <div className="tw-rounded-3xl tw-border tw-border-slate-200 tw-bg-slate-50 tw-p-5 tw-shadow-sm tw-sm:tw-p-8">
          <div className="tw-rounded-2xl tw-border tw-border-slate-200 tw-bg-white tw-p-5 tw-shadow-sm">
            <div className="tw-mb-5 tw-flex tw-items-center tw-justify-between tw-border-b tw-border-slate-100 tw-pb-4"><div><span className="tw-text-xs tw-font-semibold tw-uppercase tw-tracking-wider tw-text-slate-400">Website workspace</span><h2 className="tw-mt-1 tw-text-lg tw-font-semibold">Your website, in progress</h2></div><span className="tw-rounded-full tw-bg-emerald-50 tw-px-3 tw-py-1 tw-text-xs tw-font-medium tw-text-emerald-700">Preview</span></div>
            <div className="tw-grid tw-gap-3 tw-sm:tw-grid-cols-[1fr_130px]">
              <div className="tw-rounded-xl tw-bg-slate-950 tw-p-5 tw-text-white"><span className="tw-text-xs tw-text-slate-300">PAGE CANVAS</span><div className="tw-mt-5 tw-h-2 tw-w-2/3 tw-rounded tw-bg-white/80"/><div className="tw-mt-3 tw-h-2 tw-w-5/6 tw-rounded tw-bg-white/30"/><div className="tw-mt-6 tw-h-8 tw-w-24 tw-rounded-md tw-bg-blue-500"/></div>
              <div className="tw-space-y-3"><div className="tw-rounded-xl tw-border tw-border-slate-200 tw-p-3"><Brush size={17}/><span className="tw-mt-2 tw-block tw-text-xs tw-font-medium">Visual design</span></div><div className="tw-rounded-xl tw-border tw-border-slate-200 tw-p-3"><Layers3 size={17}/><span className="tw-mt-2 tw-block tw-text-xs tw-font-medium">Page structure</span></div><div className="tw-rounded-xl tw-border tw-border-slate-200 tw-p-3"><Globe2 size={17}/><span className="tw-mt-2 tw-block tw-text-xs tw-font-medium">Publishing</span></div></div>
            </div>
            <div className="tw-mt-4 tw-flex tw-items-center tw-justify-between tw-rounded-xl tw-bg-slate-50 tw-px-4 tw-py-3 tw-text-xs tw-text-slate-500"><span>Draft → Review → Publish</span><ShieldCheck size={16}/></div>
          </div>
        </div>
      </section>

      <section id="capabilities" className="tw-border-y tw-border-slate-100 tw-bg-slate-50 tw-py-20">
        <div className="tw-mx-auto tw-max-w-7xl tw-px-6"><div className="tw-max-w-2xl"><p className="tw-text-xs tw-font-semibold tw-uppercase tw-tracking-widest tw-text-blue-700">One connected workspace</p><h2 className="tw-mt-3 tw-text-3xl tw-font-semibold tw-tracking-tight">Everything needed to build and manage a public website.</h2></div>
          <div className="tw-mt-10 tw-grid tw-gap-5 tw-md:tw-grid-cols-3">
            <article className="tw-rounded-2xl tw-border tw-border-slate-200 tw-bg-white tw-p-6"><Brush className="tw-text-blue-700"/><h3 className="tw-mt-5 tw-text-lg tw-font-semibold">Visual Website Builder</h3><p className="tw-mt-2 tw-leading-7 tw-text-slate-600">Compose responsive pages with reusable sections, blocks, visual treatments and interaction presets.</p></article>
            <article className="tw-rounded-2xl tw-border tw-border-slate-200 tw-bg-white tw-p-6"><Blocks className="tw-text-blue-700"/><h3 className="tw-mt-5 tw-text-lg tw-font-semibold">Simple Content Editor</h3><p className="tw-mt-2 tw-leading-7 tw-text-slate-600">Let business teams update structured page content without needing to work in a design canvas.</p></article>
            <article className="tw-rounded-2xl tw-border tw-border-slate-200 tw-bg-white tw-p-6"><Globe2 className="tw-text-blue-700"/><h3 className="tw-mt-5 tw-text-lg tw-font-semibold">Managed publishing</h3><p className="tw-mt-2 tw-leading-7 tw-text-slate-600">Manage drafts, reviews and published revisions with tenant-aware website hosting.</p></article>
          </div>
        </div>
      </section>

      <section id="workflow" className="tw-mx-auto tw-max-w-7xl tw-px-6 tw-py-20"><p className="tw-text-xs tw-font-semibold tw-uppercase tw-tracking-widest tw-text-blue-700">A clear workflow</p><h2 className="tw-mt-3 tw-text-3xl tw-font-semibold tw-tracking-tight">From first page to published website.</h2><div className="tw-mt-9 tw-grid tw-gap-6 tw-md:tw-grid-cols-3">{[{n:"01",t:"Design",d:"Build page structure and apply reusable visual treatments."},{n:"02",t:"Edit",d:"Create and maintain content through familiar editing experiences."},{n:"03",t:"Publish",d:"Review changes and publish an approved revision to the tenant website."}].map(x=><div key={x.n} className="tw-border-t-2 tw-border-slate-900 tw-pt-4"><span className="tw-text-sm tw-text-slate-400">{x.n}</span><h3 className="tw-mt-3 tw-text-xl tw-font-semibold">{x.t}</h3><p className="tw-mt-2 tw-leading-7 tw-text-slate-600">{x.d}</p></div>)}</div></section>
      <footer className="tw-border-t tw-border-slate-200"><div className="tw-mx-auto tw-flex tw-max-w-7xl tw-flex-col tw-gap-3 tw-px-6 tw-py-7 tw-text-sm tw-text-slate-500 tw-sm:tw-flex-row tw-sm:tw-items-center tw-sm:tw-justify-between"><span>© {new Date().getFullYear()} DruChi Studio · EAOS</span><button type="button" onClick={onSignIn} className="tw-font-medium tw-text-slate-800 tw-hover:tw-text-blue-700">Sign in to Studio</button></div></footer>
    </main>
  );
}
