ProgressBar shows how far a long task has got: baking, importing, building.

You provide a `label` that says what is happening, and a `value` from 0 to 1 when you know it.

- Give a real `value` whenever the task can report one, and keep it honest: do not race to 90% and stall. Leave `value` out only when the length is unknown.
- Without a `value` the bar moves to show work is continuing. When the system asks for reduced motion it holds still instead, so the label must carry the meaning.
- Name the step, not the mechanism: "Baking lighting, scene 2 of 3", not "Processing".
- `status="error"` or `"success"` recolours the fill when the task ends; change the label to say what happened and what to do next.
- `inline` puts label, bar and percentage on one line for a status bar.
