# Reference implementation

`bottlenose-studio.js` is every component in this package as working React, with `bottlenose-studio.css` for styles and `bottlenose-studio.d.ts` documenting every prop.

**Do not ship this.** The engine draws its own interface. This code exists so that behaviour is never ambiguous: how focus moves, what a button does, how each state looks. When a component's written rules and this code disagree, the written rules win and the code has a bug.

Read it for:

- **Behaviour.** Input handling, focus order, states, timers.
- **Measurements.** Every size, gap and radius is in the CSS, in tokens.
- **Structure.** What parts a component has and how they nest.

CSS classes start with `ee-`. `../previews/` runs this code so you can try each component.
