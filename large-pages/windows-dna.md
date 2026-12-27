AMD Ryzen 5 3600 6-Core Processor. Layouts of the code: 5.

Each is the middle of the layouts, and the lowest and the highest. A difference that's smaller than those ranges isn't one.

| Nanoseconds, or as it says | As it is | With the hint for 64 KB pages | Each array reserves 64 MB, not 2 GB |
|---|---|---|---|
| The longest `Add` while an array grows to 1,000,000 items | 18.00 µs (15.20–18.40) | 49.30 µs (45.90–50.40) | 17.50 µs (15.80–21.00) |
| `Add` while it grows to 1,000,000 items | 3.42 (3.37–3.43) | 2.91 (2.89–2.93) | 3.41 (3.41–3.44) |
| `Add` with room, 1,000 items | 0.98 (0.97–1.22) | 0.98 (0.97–1.21) | 0.98 (0.97–1.21) |
| `Add` with room, 1,000,000 items, once | 3.03 (2.38–3.44) | 3.12 (2.97–3.15) | 3.24 (2.76–3.45) |
| `Add` with room, 1,000,000 items, ten times | 2.12 (1.29–2.13) | 2.05 (1.30–2.13) | 2.08 (1.30–2.15) |
| Make an array, add 16 items and destroy it | 202.80 (201.30–210.33) | 201.85 (200.51–209.90) | 203.23 (201.09–209.73) |
| Read by index, 1,000 items | 0.74 (0.73–0.81) | 0.75 (0.73–0.80) | 0.75 (0.73–0.81) |
| Read by span, 1,000 items | 0.27 (0.26–0.29) | 0.29 (0.27–0.34) | 0.27 (0.26–0.34) |
| Read a new array of 1,000,000 items in a random order, once | 8.07 (7.87–8.36) | 7.92 (7.85–8.51) | 8.09 (7.90–8.52) |
| The same, ten times | 7.35 (7.04–7.87) | 7.37 (6.51–8.02) | 7.25 (7.17–7.98) |
| Get a component of one of 10,000 entities | 18.26 (18.19–18.58) | 18.05 (18.02–18.25) | 18.17 (18.12–18.26) |
| Get a component of one of 100,000 entities | 32.78 (24.51–41.57) | 31.18 (24.27–35.76) | 23.71 (23.57–23.88) |
| Make an entity | 237.84 (232.13–241.74) | 243.55 (235.13–244.68) | 236.32 (232.58–241.30) |
| Destroy an entity | 98.68 (68.49–108.10) | 90.13 (66.89–114.47) | 68.20 (67.62–77.04) |
| Replace an entity, one of 100,000 | 377.17 (362.53–393.18) | 384.50 (368.95–400.78) | 356.31 (347.47–363.86) |
| Add and remove a tag | 281.30 (265.98–334.33) | 317.41 (264.78–344.99) | 262.21 (248.35–282.66) |
| Loop over entities | 1.35 (1.30–1.37) | 1.30 (1.30–1.36) | 1.31 (1.30–1.37) |
| The longest pause while making 100,000 entities | 825.20 µs (802.10–863.00) | 831.80 µs (782.40–865.40) | 822.40 µs (742.20–847.00) |
| Add with an adder, 1,000 items | 0.50 (0.50–0.50) | 0.50 (0.50–0.51) | 0.50 (0.50–0.50) |
| Add with an adder, 1,000,000 items | 0.73 (0.69–0.78) | 0.77 (0.72–0.82) | 0.71 (0.69–0.79) |
| `AddMany`, 1,000 items | 0.66 (0.65–0.66) | 0.66 (0.65–0.66) | 0.66 (0.65–0.66) |
| `AddMany`, 1,000,000 items | 1.26 (1.15–1.46) | 1.34 (1.23–1.53) | 1.28 (1.21–1.52) |
| Make an array on a shared stack, add 16 items and destroy it | 51.77 (50.58–52.05) | 51.77 (50.37–51.80) | 51.77 (50.41–51.77) |
| The same with an adder | 43.44 (42.94–45.68) | 43.20 (42.94–46.10) | 43.18 (42.94–45.93) |
| `Add` with room, above an array of 400 KB, 1,000 items | 0.98 (0.97–1.22) | 0.98 (0.97–1.21) | 0.98 (0.97–1.21) |
| Read by index there | 0.74 (0.74–0.82) | 0.74 (0.74–0.80) | 0.74 (0.74–0.81) |
| Read a new array of 1,000,000 items in a random order, on a stack that's kept | 8.18 (7.87–8.45) | 8.17 (8.09–8.39) | 8.05 (7.85–8.23) |
| `Add` with room there, 1,000,000 items | 2.73 (2.19–2.98) | 2.33 (2.21–2.98) | 3.18 (2.48–3.21) |
| Make an array on `Memory.Stack`, add 16 items and destroy it | 53.43 (51.77–55.11) | 52.74 (51.29–56.30) | 53.01 (51.90–54.63) |
| Read the first item of a random one of 2 arrays | 1.13 (1.12–1.13) | 1.12 (1.12–1.13) | 1.12 (1.12–1.12) |
| `Add` to a random one of 32 arrays | 3.12 (2.82–5.15) | 3.07 (2.82–5.13) | 2.92 (2.86–5.16) |
| Read the first item of a random one of 32 arrays | 1.13 (1.12–1.13) | 1.12 (1.12–1.13) | 1.12 (1.12–1.13) |
| `Add` to a random one of 512 arrays | 7.66 (4.20–9.56) | 4.33 (3.91–9.55) | 9.64 (3.95–9.67) |
| Read the first item of a random one of 512 arrays | 1.62 (1.60–1.63) | 1.63 (1.61–1.64) | 1.61 (1.60–1.65) |
| `Add` to a random one of 32 of the 512, each 16 after the one before | 3.10 (2.91–4.08) | 3.58 (2.88–5.11) | 3.00 (2.85–5.21) |
| Read the first item of a random one of those 32 | 1.13 (1.13–1.13) | 1.13 (1.13–1.15) | 1.13 (1.13–1.14) |
| 6 `ArrayBounded`s of 10,000 numbers in step, each number | 0.48 (0.48–0.48) | 0.48 (0.48–0.49) | 0.49 (0.48–0.49) |
| 12 `ArrayBounded`s of 10,000 numbers in step, each number | 0.50 (0.50–0.50) | 0.50 (0.50–0.51) | 0.50 (0.50–0.51) |
| 12 `ArrayBounded`s of 300,000 numbers in step, each number | 6.72 (6.70–6.72) | 6.71 (6.69–6.72) | 6.71 (6.70–6.72) |
| 6 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.48 (0.48–0.49) | 0.48 (0.48–0.63) | 0.48 (0.48–0.50) |
| 12 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.50 (0.50–0.50) | 0.50 (0.50–0.51) | 0.50 (0.50–0.58) |
| 12 columns of 10,000 entities in step, each number | 0.51 (0.50–0.51) | 0.50 (0.50–0.51) | 0.50 (0.50–0.52) |
| Read one `ArrayDynamic` and write the next, 1,000 items | 0.73 (0.73–0.73) | 0.73 (0.73–0.73) | 0.73 (0.73–0.73) |
| Read a random one of 30,000 items of 64 bytes, `ArrayDynamic` | 1.47 (1.03–4.15) | 1.07 (1.00–4.04) | 1.03 (1.03–1.03) |
| The same, `ArrayBounded` | 1.16 (1.15–1.16) | 1.16 (1.15–1.17) | 1.17 (1.16–1.20) |
| The 12 `ArrayDynamic`s in step, each from 128 bytes further on than the one before | 0.50 (0.50–0.56) | 0.50 (0.50–0.50) | 0.50 (0.50–0.50) |
| Read one `ArrayDynamic` and write the next, from 128 bytes further on | 0.73 (0.73–0.73) | 0.73 (0.73–0.73) | 0.73 (0.73–0.73) |
| `Add` to a random one of 128 arrays | 7.75 (3.75–7.92) | 7.73 (3.76–7.85) | 7.32 (3.75–7.73) |
| Read the first item of a random one of 128 arrays | 1.29 (1.29–1.32) | 1.29 (1.28–1.30) | 1.28 (1.28–1.29) |
| `Add` to a random one of 256 arrays, each 16 after the one before | 4.13 (4.04–9.87) | 4.79 (3.98–9.79) | 4.20 (3.96–9.82) |
| Read the first item of a random one of those 256 | 1.69 (1.69–1.69) | 1.69 (1.69–1.70) | 1.69 (1.69–1.70) |
| `Add` to a random one of 1,024 arrays | 11.84 (6.22–11.93) | 11.82 (9.59–11.95) | 9.84 (4.68–11.95) |
| Read the first item of a random one of 1,024 arrays | 1.71 (1.70–1.72) | 1.70 (1.70–1.72) | 1.71 (1.70–1.73) |
| `Add` to a random one of 4,096 arrays | 47.27 (39.85–53.11) | 40.24 (33.91–94.76) | 28.32 (19.16–43.53) |
| Read the first item of a random one of 4,096 arrays | 17.07 (16.46–17.46) | 18.04 (16.81–18.57) | 14.16 (14.11–14.46) |
| Read the first item of a random one of 32 arrays, each 89 after the one before | 1.86 (1.85–1.91) | 1.88 (1.86–1.88) | 1.86 (1.85–1.92) |
| Make an array that needs a new stack, and add one item | 2.98 µs (2.97–3.02) | 3.04 µs (3.02–3.07) | 2.95 µs (2.95–2.99) |

What a read costs on this computer, when it waits for the one before it and goes to a random place:

| In this much memory | Nanoseconds |
|---|---|
| 16 KB | 1.92 (1.92–1.92) |
| 256 KB | 3.52 (3.51–3.53) |
| 8 MB | 11.35 (11.28–11.90) |
| 128 MB | 86.50 (86.23–86.78) |

In some runs, Windows gives slow memory. Each is the middle of 20 runs, the lowest and the highest, and how many runs were slow: they took more than 1.5 times as long as the fastest one of the row.

| Nanoseconds | As it is | With the hint for 64 KB pages | Each array reserves 64 MB, not 2 GB |
|---|---|---|---|
| Get a component of one of 100,000 entities | 24.96 (23.59–46.25), 3 slow | 27.44 (23.69–42.57), 1 slow | 24.02 (23.69–27.79), 0 slow |
| Destroy an entity | 82.71 (64.05–125.61), 2 slow | 82.34 (63.30–115.80), 6 slow | 67.92 (63.72–83.50), 0 slow |
| Add and remove a tag | 301.45 (257.11–393.32), 1 slow | 317.56 (252.75–368.17), 0 slow | 280.57 (256.12–332.19), 0 slow |
| Read a random one of 30,000 items of 64 bytes, `ArrayDynamic` | 1.16 (1.03–4.38), 6 slow | 1.83 (1.00–4.59), 10 slow | 1.03 (1.03–1.15), 0 slow |
| The same, `ArrayBounded` | 1.38 (1.15–4.70), 8 slow | 1.25 (1.15–4.94), 5 slow | 1.38 (1.15–3.19), 9 slow |

Each is the middle of 5 runs, and the shortest and the longest.

| Seconds to replay | As it is | With the hint for 64 KB pages | Each array reserves 64 MB, not 2 GB |
|---|---|---|---|
| ArenaOS | 8.66 (8.61–8.82) | 8.80 (8.77–8.91) | 8.66 (8.65–8.88) |
| PlanetOS | 3.30 (3.17–3.31) | 3.34 (3.24–3.38) | 3.26 (3.07–3.37) |
