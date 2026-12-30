# React

`bottlenose-web.js` is the web tier as working React components. It is one classic script that reads `window.React` and adds the components to `window.Bottlenose`. `bottlenose-web.css` styles them using the variables in `design/ux/foundations/tokens.css`. `bottlenose-web.d.ts` documents every prop.

Two ways to use it:

- **As a reference.** Rebuild each component in your project's own style (function components, your CSS approach), keeping the markup, class behaviour and measurements. This is the better route for a real codebase.
- **As it is.** Load React 18, `tokens.css`, `bottlenose-web.css` and `bottlenose-web.js`, then use `window.Bottlenose.WebButton` and the rest. `previews/` does exactly this.

Keep the component names and the `Web` prefix either way.
