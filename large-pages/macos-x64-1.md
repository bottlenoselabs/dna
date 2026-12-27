# Larger pages of memory

- Computer: Apple M4, macOS 27.2.1, X64.
- It has run for 275 hours. The longer a computer runs, the fewer large pages it can give.
- An ordinary page has 4 KB.

## What the operating system gives

- 4 KB pages: given. One write brought 4 of the first 512 pages.
- 2 MB pages, 64 MB at once: refused, error 22 (Invalid argument).
- 2 MB pages: refused, error 22 (Invalid argument).

## One read on each page

Reads of the same number of cache lines, in a random order. In nanoseconds for each read: the middle one of the rounds, with the least and the most.

- *Follow*: each read needs the one before. *List*: it doesn't, so the CPU works on several at once.
- *Packed*: the lines lie next to each other, so there are few pages to find.
- *Neighbours*: each line is on a page of its own, and these pages lie next to each other. What's more than in *packed* is what finding the pages costs.
- *2 GB apart*: the same, but each page is in a reservation of its own, as the first items of many arrays are in DNA. *64 MB apart* is what `MaximumStackBytes` at 64 MB would give.

| Lines | Reads | Packed | Neighbours, 4 KB pages | 64 MB apart, 4 KB pages | 2 GB apart, 4 KB pages |
| ---: | --- | ---: | ---: | ---: | ---: |
| 32 | Follow | 0.69 (0.68–0.85) | 0.69 (0.68–0.74) | 0.68 (0.68–0.70) | 0.69 (0.68–0.81) |
| 32 | List | 0.29 (0.28–0.30) | 0.29 (0.27–0.29) | 0.29 (0.28–0.30) | 0.29 (0.28–0.29) |
| 64 | Follow | 0.69 (0.69–0.77) | 0.70 (0.69–0.87) | 0.70 (0.69–0.75) | 0.69 (0.68–0.70) |
| 64 | List | 0.29 (0.28–0.34) | 0.30 (0.28–0.30) | 0.29 (0.28–0.32) | 0.29 (0.27–0.30) |
| 128 | Follow | 0.68 (0.67–0.70) | 0.69 (0.67–0.70) | 0.99 (0.98–1.02) | 1.00 (1.00–1.02) |
| 128 | List | 0.29 (0.27–0.30) | 0.30 (0.29–0.40) | 0.30 (0.29–0.31) | 0.31 (0.29–0.31) |
| 256 | Follow | 0.68 (0.68–0.69) | 2.07 (2.04–2.23) | 2.07 (2.04–2.12) | 2.02 (1.99–2.14) |
| 256 | List | 0.29 (0.28–0.30) | 0.33 (0.33–0.36) | 0.34 (0.32–0.44) | 0.33 (0.33–0.35) |
| 512 | Follow | 0.69 (0.68–0.71) | 2.06 (2.05–2.16) | 2.09 (2.07–2.09) | 2.08 (2.06–2.58) |
| 512 | List | 0.30 (0.30–0.34) | 0.41 (0.38–0.43) | 0.42 (0.40–0.43) | 0.41 (0.41–0.42) |
| 1,024 | Follow | 0.70 (0.68–2.52) | 2.06 (2.04–2.10) | 3.21 (3.01–3.38) | 3.27 (3.14–9.20) |
| 1,024 | List | 0.37 (0.35–0.39) | 0.58 (0.56–0.60) | 0.60 (0.59–0.63) | 0.60 (0.59–1.93) |
| 2,048 | Follow | 5.74 (4.71–5.85) | 6.15 (5.56–6.31) | 6.20 (5.61–6.54) | 6.30 (5.73–6.55) |
| 2,048 | List | 0.54 (0.52–0.62) | 0.72 (0.68–0.74) | 0.72 (0.68–0.74) | 0.73 (0.67–0.74) |
| 4,096 | Follow | 5.84 (4.74–5.95) | 13.6 (12.0–14.5) | 25.1 (23.6–27.6) | 30.0 (27.3–32.8) |
| 4,096 | List | 0.63 (0.62–0.68) | 0.86 (0.83–0.89) | 1.19 (1.18–1.30) | 1.71 (1.45–1.74) |

## Slow memory, before the reads of an array

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 4 KB pages | 0.61 (0.55–0.68) | 0 of 480 |

## Reads of an array

In nanoseconds for each read: the middle one of the rounds, with the least and the most. Each round takes new memory. Items have 16 bytes. A difference is bold if the slowest round of one was faster than the fastest of the other.

- *Follow*: each read needs the one before, in a random order.
- *Follow, few pages at once*: the same, but it stays in 2 MB for a while, so that a page is found once for several reads. Where the system has no pages of 2 MB, this estimates what they'd give from 64 MB on. Near the size of the last cache, the order alone changes the times.
- *List*: reads items at random places from a list, without waiting for the read before.
- *Look up*: reads a record of 24 bytes at a random place and then the item at the row that's in it, as `Entity.Get` does in DNA. Both lie in that much memory together.
- *In order*: reads one item after the other.

| Memory | Reads | 4 KB pages |
| ---: | --- | ---: |
| 1 MB | Follow | 7.02 (6.03–7.09) |
| 1 MB | Follow, few pages at once | 7.31 (6.29–9.33) |
| 1 MB | List | 0.60 (0.57–1.35) |
| 1 MB | Look up | 1.09 (1.05–2.03) |
| 1 MB | In order | 0.28 (0.28–0.34) |
| 2 MB | Follow | 6.73 (6.67–7.81) |
| 2 MB | Follow, few pages at once | 6.81 (6.74–7.96) |
| 2 MB | List | 0.61 (0.61–0.63) |
| 2 MB | Look up | 1.19 (1.17–1.23) |
| 2 MB | In order | 0.29 (0.29–0.29) |
| 4 MB | Follow | 7.92 (6.93–7.98) |
| 4 MB | Follow, few pages at once | 7.82 (7.49–8.12) |
| 4 MB | List | 0.64 (0.61–0.65) |
| 4 MB | Look up | 1.26 (1.18–1.29) |
| 4 MB | In order | 0.28 (0.28–0.30) |
| 8 MB | Follow | 7.87 (7.05–10.2) |
| 8 MB | Follow, few pages at once | 6.82 (6.80–9.02) |
| 8 MB | List | 0.64 (0.63–0.67) |
| 8 MB | Look up | 1.30 (1.25–1.48) |
| 8 MB | In order | 0.29 (0.28–0.29) |
| 16 MB | Follow | 16.4 (15.7–17.6) |
| 16 MB | Follow, few pages at once | 19.9 (16.3–25.7) |
| 16 MB | List | 0.80 (0.79–1.05) |
| 16 MB | Look up | 1.58 (1.52–1.95) |
| 16 MB | In order | 0.29 (0.29–0.30) |
| 32 MB | Follow | 80.8 (73.3–86.7) |
| 32 MB | Follow, few pages at once | 88.0 (82.0–88.8) |
| 32 MB | List | 2.39 (2.29–4.05) |
| 32 MB | Look up | 4.28 (4.17–4.45) |
| 32 MB | In order | 0.29 (0.28–0.32) |
| 64 MB | Follow | 96.4 (94.3–97.9) |
| 64 MB | Follow, few pages at once | 92.5 (91.4–97.5) |
| 64 MB | List | 2.93 (2.90–2.98) |
| 64 MB | Look up | 6.24 (6.13–6.67) |
| 64 MB | In order | 0.29 (0.29–0.30) |
| 256 MB | Follow | 100.2 (99.3–102.7) |
| 256 MB | Follow, few pages at once | 93.7 (92.8–95.3) |
| 256 MB | List | 3.46 (3.45–3.65) |
| 256 MB | Look up | 7.43 (7.35–7.63) |
| 256 MB | In order | 0.29 (0.29–0.30) |

## Slow memory, after them

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 4 KB pages | 0.62 (0.58–0.64) | 0 of 480 |

## New memory

In nanoseconds for each item of 16 bytes that's written in order. *New* is the first time, when the operating system has to find a page and clear it. In brackets are the least and the most of 7 groups of rounds.

| Memory | Write | 4 KB pages |
| ---: | --- | ---: |
| 2 MB | New, with asking for it | 2.54 (2.52–2.60) |
| 2 MB | Again | 0.31 (0.31–0.32) |
| 2 MB | Giving it back | 0.16 (0.15–0.16) |
| 16 MB | New, with asking for it | 2.66 (2.63–2.75) |
| 16 MB | Again | 0.32 (0.32–0.34) |
| 16 MB | Giving it back | 0.18 (0.18–0.19) |
| 64 MB | New, with asking for it | 2.70 (2.65–2.78) |
| 64 MB | Again | 0.45 (0.39–0.53) |
| 64 MB | Giving it back | 0.23 (0.21–0.24) |

## An array that grows

It grows as an `ArrayDynamic` in DNA does: it reserves 2 GB of addresses, starts with one page, and doubles what it has, up to 1 MB at once. In nanoseconds for each item of 16 bytes, with reserving and giving back. In brackets are the least and the most of 7 groups of rounds.

| Items | 4 KB pages |
| ---: | ---: |
| 1,000 | 11.7 (10.7–12.2) |
| 10,000 | 4.67 (4.58–4.78) |
| 100,000 | 3.58 (3.54–3.75) |
| 1,000,000 | 3.58 (3.58–3.63) |
