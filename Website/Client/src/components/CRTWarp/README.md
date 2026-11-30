# CRTWarp

JavaScript + CSS component from [React Bits](https://reactbits.dev/backgrounds/crt-warp),
by David Haz. Source installed from https://reactbits.dev/r/CRTWarp-JS-CSS.json.

`CRTWarp.jsx` and `CRTWarp.css` retain the upstream implementation.
`CRTWarp.d.ts` supplies prop types for this TypeScript application.

The home page limits the effect to 30 FPS and 1.5 DPR and offers a pause control.
The component respects reduced motion and skips rendering when offscreen or the
document is hidden. Without WebGL2, the panel keeps its dark CSS background.
