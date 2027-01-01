# StudioMemorySnapshots

StudioMemorySnapshots shows the memory snapshots taken in a running game, and what changed between two of them.

You provide the `snapshots`, and the `comparison` for the two that are ticked.

- Use it to find memory that keeps growing. The snapshots are taken in the game, from the debug menu or `DevProfileMemoryHistory`; this is where they are read.
- **A card is a snapshot,** in the order they were taken: its name, when it was taken, how much memory was in use, and how that differs from the one before, in words: "70.0 MB more than Snapshot 2".
- **Tick one to see what is in it,** by allocator, biggest first. **Tick two to compare them.** Ticking a third unticks the one ticked first. A ticked card has a neutral `toggle-on` border; the check box stays `accent`.
- **The comparison has three parts,** each named in words: in both snapshots, freed after the first, new since the first. They are told apart by shape as well as shade: a solid gray, a dashed outline, a solid white. No status colour is used, because more memory is not always wrong.
- The table lists each allocator in both snapshots and the change, biggest growth first, with the total last.
- Write for people who are not programmers: "in use", "freed", "new", never "retained" or "survived".
- Sizes are in B, KB, MB or GB, by 1024. Counts are shortened: "16.2 M allocations".
- With no snapshots it says how to take one.
- For captured frames there is no Studio component yet.

## Props

```ts
export interface StudioMemorySnapshotAllocator {
  /** The allocator's name, in the game's own words: "Entities". */
  label: string;
  /** Bytes in use. */
  used: number;
  /** How many allocations. */
  count?: number;
}

export interface StudioMemorySnapshot {
  id: string;
  /** "Snapshot 1", or a name the person gave it. */
  name: string;
  /** Seconds since the game started. */
  at?: number;
  /** Bytes in use. */
  used: number;
  /** Bytes the game reserved from the operating system. */
  reserved?: number;
  /** How many allocations. */
  count?: number;
  allocators?: StudioMemorySnapshotAllocator[];
}

export interface StudioMemorySnapshotsProps {
  /** In the order they were taken. */
  snapshots: StudioMemorySnapshot[];
  /** Ids of the ticked snapshots, two at most. Leave out to let the component keep it. */
  selected?: string[];
  defaultSelected?: string[];
  onSelect?: (ids: string[]) => void;
  /** For the two ticked snapshots, in bytes: what is in both, what is only in the later one, and what is only in the earlier one. Leave out to show the table alone. */
  comparison?: { survived: number; added: number; freed: number };
  /** What to say when there are no snapshots. */
  emptyHint?: string;
  className?: string;
}
```

[See it working](../previews/StudioMemorySnapshots.html) (open the file in a browser).
