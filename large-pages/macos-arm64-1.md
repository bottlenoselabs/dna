# Larger pages of memory

- Computer: Apple M4, macOS 27.2.1, Arm64.
- It has run for 275 hours. The longer a computer runs, the fewer large pages it can give.
- An ordinary page has 16 KB.

## What the operating system gives

- 16 KB pages: given. One write brought 1 of the first 128 pages.
- 2 MB pages, 64 MB at once: refused, error 22 (Invalid argument).
- 2 MB pages: refused, error 22 (Invalid argument).

## One read on each page

Reads of the same number of cache lines, in a random order. In nanoseconds for each read: the middle one of the rounds, with the least and the most.

- *Follow*: each read needs the one before. *List*: it doesn't, so the CPU works on several at once.
- *Packed*: the lines lie next to each other, so there are few pages to find.
- *Neighbours*: each line is on a page of its own, and these pages lie next to each other. What's more than in *packed* is what finding the pages costs.
- *2 GB apart*: the same, but each page is in a reservation of its own, as the first items of many arrays are in DNA. *64 MB apart* is what `MaximumStackBytes` at 64 MB would give.

| Lines | Reads | Packed | Neighbours, 16 KB pages | 64 MB apart, 16 KB pages | 2 GB apart, 16 KB pages |
| ---: | --- | ---: | ---: | ---: | ---: |
| 32 | Follow | 0.71 (0.69–0.80) | 0.72 (0.70–0.77) | 0.70 (0.69–0.81) | 0.72 (0.67–0.73) |
| 32 | List | 0.29 (0.29–0.30) | 0.29 (0.29–0.30) | 0.30 (0.29–0.31) | 0.30 (0.29–0.31) |
| 64 | Follow | 0.70 (0.68–1.29) | 0.72 (0.70–1.19) | 0.70 (0.69–1.17) | 0.72 (0.68–1.08) |
| 64 | List | 0.30 (0.29–0.90) | 0.30 (0.30–0.78) | 0.29 (0.29–0.85) | 0.29 (0.28–0.91) |
| 128 | Follow | 0.69 (0.68–0.75) | 0.73 (0.71–0.79) | 1.03 (1.02–1.08) | 0.69 (0.67–0.77) |
| 128 | List | 0.30 (0.29–0.33) | 0.30 (0.28–0.33) | 0.30 (0.29–0.33) | 0.30 (0.29–0.33) |
| 256 | Follow | 0.69 (0.68–0.72) | 2.09 (2.06–2.20) | 2.03 (2.02–2.19) | 2.04 (2.02–2.07) |
| 256 | List | 0.29 (0.29–0.30) | 0.34 (0.32–0.35) | 0.34 (0.33–0.34) | 0.33 (0.32–0.34) |
| 512 | Follow | 0.70 (0.68–0.82) | 2.10 (2.06–2.24) | 2.09 (2.07–2.13) | 2.09 (2.06–2.11) |
| 512 | List | 0.29 (0.28–0.30) | 0.37 (0.35–0.43) | 0.38 (0.36–0.39) | 0.37 (0.36–0.38) |
| 1,024 | Follow | 0.69 (0.68–0.70) | 2.11 (2.09–2.17) | 2.19 (2.17–2.40) | 2.18 (2.13–2.43) |
| 1,024 | List | 0.33 (0.32–0.36) | 0.53 (0.52–0.55) | 0.56 (0.53–0.57) | 0.55 (0.53–0.57) |
| 2,048 | Follow | 5.13 (4.76–5.79) | 5.47 (5.32–6.23) | 6.14 (5.44–7.08) | 5.74 (5.51–6.39) |
| 2,048 | List | 0.46 (0.45–0.48) | 0.74 (0.67–0.80) | 0.72 (0.71–0.76) | 0.72 (0.71–0.75) |
| 4,096 | Follow | 5.36 (4.82–5.89) | 13.1 (12.0–14.9) | 21.2 (18.8–22.2) | 27.0 (24.2–27.4) |
| 4,096 | List | 0.56 (0.55–0.59) | 0.85 (0.82–0.88) | 1.06 (0.98–1.08) | 1.29 (1.16–1.40) |

## Slow memory, before the reads of an array

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 16 KB pages | 0.55 (0.49–0.64) | 0 of 480 |

## Reads of an array

In nanoseconds for each read: the middle one of the rounds, with the least and the most. Each round takes new memory. Items have 16 bytes. A difference is bold if the slowest round of one was faster than the fastest of the other.

- *Follow*: each read needs the one before, in a random order.
- *Follow, few pages at once*: the same, but it stays in 2 MB for a while, so that a page is found once for several reads. Where the system has no pages of 2 MB, this estimates what they'd give from 64 MB on. Near the size of the last cache, the order alone changes the times.
- *List*: reads items at random places from a list, without waiting for the read before.
- *Look up*: reads a record of 24 bytes at a random place and then the item at the row that's in it, as `Entity.Get` does in DNA. Both lie in that much memory together.
- *In order*: reads one item after the other.

| Memory | Reads | 16 KB pages |
| ---: | --- | ---: |
| 1 MB | Follow | 4.86 (4.83–5.66) |
| 1 MB | Follow, few pages at once | 4.84 (4.82–6.06) |
| 1 MB | List | 0.50 (0.49–0.52) |
| 1 MB | Look up | 0.90 (0.88–0.91) |
| 1 MB | In order | 0.31 (0.30–0.31) |
| 2 MB | Follow | 5.91 (4.84–5.95) |
| 2 MB | Follow, few pages at once | 5.91 (4.82–5.94) |
| 2 MB | List | 0.55 (0.54–0.56) |
| 2 MB | Look up | 1.00 (0.95–1.02) |
| 2 MB | In order | 0.30 (0.30–0.32) |
| 4 MB | Follow | 6.62 (6.00–7.06) |
| 4 MB | Follow, few pages at once | 5.52 (4.91–6.03) |
| 4 MB | List | 0.57 (0.55–0.59) |
| 4 MB | Look up | 1.04 (0.98–1.06) |
| 4 MB | In order | 0.30 (0.30–0.30) |
| 8 MB | Follow | 6.81 (6.75–8.21) |
| 8 MB | Follow, few pages at once | 5.84 (4.95–6.01) |
| 8 MB | List | 0.58 (0.56–0.60) |
| 8 MB | Look up | 1.05 (1.03–1.07) |
| 8 MB | In order | 0.30 (0.30–0.30) |
| 16 MB | Follow | 14.2 (12.9–24.3) |
| 16 MB | Follow, few pages at once | 17.5 (14.7–19.9) |
| 16 MB | List | 0.59 (0.58–0.60) |
| 16 MB | Look up | 1.10 (1.06–1.17) |
| 16 MB | In order | 0.31 (0.30–0.31) |
| 32 MB | Follow | 73.1 (70.6–80.3) |
| 32 MB | Follow, few pages at once | 83.5 (80.8–86.9) |
| 32 MB | List | 1.66 (1.62–1.92) |
| 32 MB | Look up | 3.21 (3.17–3.58) |
| 32 MB | In order | 0.30 (0.29–0.31) |
| 64 MB | Follow | 92.7 (91.3–93.0) |
| 64 MB | Follow, few pages at once | 89.0 (88.9–93.2) |
| 64 MB | List | 2.42 (2.38–2.50) |
| 64 MB | Look up | 5.28 (4.88–5.48) |
| 64 MB | In order | 0.30 (0.29–0.38) |
| 256 MB | Follow | 96.9 (95.6–98.3) |
| 256 MB | Follow, few pages at once | 89.7 (89.0–90.4) |
| 256 MB | List | 3.18 (3.12–3.35) |
| 256 MB | Look up | 6.37 (6.30–6.60) |
| 256 MB | In order | 0.30 (0.29–0.31) |

## Slow memory, after them

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 16 KB pages | 0.55 (0.50–0.58) | 0 of 480 |

## New memory

In nanoseconds for each item of 16 bytes that's written in order. *New* is the first time, when the operating system has to find a page and clear it. In brackets are the least and the most of 7 groups of rounds.

| Memory | Write | 16 KB pages |
| ---: | --- | ---: |
| 2 MB | New, with asking for it | 0.85 (0.84–0.90) |
| 2 MB | Again | 0.25 (0.24–0.25) |
| 2 MB | Giving it back | 0.05 (0.05–0.06) |
| 16 MB | New, with asking for it | 0.89 (0.88–0.94) |
| 16 MB | Again | 0.26 (0.25–0.28) |
| 16 MB | Giving it back | 0.06 (0.05–0.06) |
| 64 MB | New, with asking for it | 0.87 (0.84–0.89) |
| 64 MB | Again | 0.39 (0.37–0.43) |
| 64 MB | Giving it back | 0.06 (0.06–0.06) |

## An array that grows

It grows as an `ArrayDynamic` in DNA does: it reserves 2 GB of addresses, starts with one page, and doubles what it has, up to 1 MB at once. In nanoseconds for each item of 16 bytes, with reserving and giving back. In brackets are the least and the most of 7 groups of rounds.

| Items | 16 KB pages |
| ---: | ---: |
| 1,000 | 6.40 (6.40–6.40) |
| 10,000 | 1.90 (1.89–1.92) |
| 100,000 | 1.20 (1.17–1.29) |
| 1,000,000 | 1.13 (1.12–1.13) |
