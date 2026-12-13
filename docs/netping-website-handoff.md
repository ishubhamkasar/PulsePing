# KasarX website handoff: PulsePing to NetPing

The website is owned by the active UI/UX and Software Product Pages & Downloads
chats. No website files were edited or deployed by this rebrand workstream.
Project inspected: `C:/Users/ishub/OneDrive/Documents/kasarx-website/website`.

Apply these changes in the owning worktree using its existing design system:

| File | Required change |
| --- | --- |
| src/data/products.ts | Change display name PulsePing to NetPing for slug pulseping; retain pending-verification status until release is actually approved. |
| src/data/site-context.ts | Change navigation label to NetPing; keep /software/pulseping URL. |
| src/data/divisions.ts | Change Software division prose from PulsePing to NetPing. |
| src/pages/software/index.astro | Replace PulsePing in title, description, lead and Meet PulsePing feature heading with NetPing. |
| src/pages/software/[slug].astro | Render the updated product display name in headings, SEO title, description, Open Graph metadata and image alt text. Verify shared-layout output in rendered HTML. |
| src/components/ProductArtwork.astro | Use the approved teal hexagon target artwork for this product through the existing component styling. Internal kind pulseping can remain. |
| scripts/verify-build.mjs | Preserve the /software/pulseping route check; add assertions that user-facing title/metadata say NetPing. |

Suggested copy: “NetPing monitors reachability, latency and packet loss for hosts
you specify in a native Windows dashboard. NetPing was previously known as
PulsePing.” Retain the free offering and existing validated capabilities. Do not
add Pro, licensing, subscriptions, scanning or discovery claims.

Keep existing repository, Releases, privacy and support URLs under
https://github.com/ishubhamkasar/PulsePing. Do not expose local unsigned candidate
downloads or claim Microsoft Store availability while certification is pending.
The eventual Store product remains 9MWSJ6ZDCNR6; verify its public page before
enabling a Store purchase/download button. Do not change legal publisher details.

Preserve /software/pulseping and its canonical URL now. A future /software/netping
route needs an explicit redirect/canonical/link migration, preserving old links.
Review all buttons, structured data, OG previews and alt text after the data edit.
Run the owning project's build/route checks and desktop/mobile visual review.
Website deployment requires separate approval.
