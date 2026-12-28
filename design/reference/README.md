# Reference implementation

`bottlenose-games.js` is every editor and player component as working React, with `bottlenose-games.css` for styles and `bottlenose-games.d.ts` documenting every prop.

**Do not ship this.** The engine draws its own interface. This code exists so that behaviour is never ambiguous: how focus moves, what a key does, when a tooltip locks, how a popup places itself, what each state looks like. When a component's written rules and this code disagree, the written rules win and the code has a bug.

Read it for:

- **Behaviour.** Keyboard handling, focus order, hover and press states, timers.
- **Measurements.** Every size, gap and radius is in the CSS, in tokens.
- **Structure.** What parts a component has and how they nest.

Editor classes start with `ee-`; player classes start with `gm-`. `previews/` runs this code so you can try each component.
