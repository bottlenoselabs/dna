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
| 32 | Follow | 0.75 (0.69–0.77) | 0.70 (0.69–0.73) | 0.71 (0.69–0.78) | 0.70 (0.69–0.73) |
| 32 | List | 0.31 (0.30–0.31) | 0.30 (0.29–0.30) | 0.30 (0.29–0.31) | 0.30 (0.29–0.31) |
| 64 | Follow | 0.75 (0.72–0.77) | 0.71 (0.69–0.77) | 0.69 (0.69–0.70) | 0.70 (0.68–0.71) |
| 64 | List | 0.30 (0.30–0.30) | 0.30 (0.30–0.30) | 0.30 (0.30–0.31) | 0.30 (0.30–0.30) |
| 128 | Follow | 0.76 (0.72–0.76) | 0.71 (0.69–0.75) | 0.87 (0.87–0.91) | 0.95 (0.94–0.99) |
| 128 | List | 0.30 (0.30–0.32) | 0.30 (0.30–0.31) | 0.30 (0.30–0.31) | 0.30 (0.30–0.31) |
| 256 | Follow | 0.74 (0.69–0.75) | 2.06 (2.05–2.13) | 2.02 (1.99–2.02) | 2.04 (2.04–2.06) |
| 256 | List | 0.30 (0.30–0.30) | 0.34 (0.34–0.34) | 0.34 (0.33–0.34) | 0.34 (0.33–0.34) |
| 512 | Follow | 0.72 (0.69–0.74) | 2.07 (2.06–2.08) | 2.10 (2.10–2.14) | 2.06 (2.05–2.10) |
| 512 | List | 0.30 (0.30–0.31) | 0.38 (0.37–0.39) | 0.39 (0.38–0.39) | 0.38 (0.37–0.40) |
| 1,024 | Follow | 0.73 (0.72–0.76) | 2.17 (2.16–2.19) | 2.16 (2.16–2.19) | 2.13 (2.12–2.18) |
| 1,024 | List | 0.34 (0.34–0.37) | 0.56 (0.56–0.58) | 0.57 (0.55–0.58) | 0.56 (0.55–0.57) |
| 2,048 | Follow | 5.73 (4.74–5.75) | 6.27 (5.65–6.33) | 6.49 (5.66–6.68) | 6.42 (5.64–6.80) |
| 2,048 | List | 0.47 (0.46–0.47) | 0.72 (0.71–0.76) | 0.73 (0.71–0.76) | 0.72 (0.71–0.74) |
| 4,096 | Follow | 5.83 (4.82–5.92) | 14.1 (12.1–14.2) | 21.2 (18.1–21.3) | 26.6 (23.1–27.3) |
| 4,096 | List | 0.60 (0.58–0.61) | 0.89 (0.85–0.91) | 1.09 (1.02–1.12) | 1.31 (1.21–1.34) |

## Slow memory, before the reads of an array

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 16 KB pages | 0.55 (0.52–0.81) | 1 of 480 |

## Reads of an array

In nanoseconds for each read: the middle one of the rounds, with the least and the most. Each round takes new memory. Items have 16 bytes. A difference is bold if the slowest round of one was faster than the fastest of the other.

- *Follow*: each read needs the one before, in a random order.
- *Follow, few pages at once*: the same, but it stays in 2 MB for a while, so that a page is found once for several reads. Where the system has no pages of 2 MB, this estimates what they'd give from 64 MB on. Near the size of the last cache, the order alone changes the times.
- *List*: reads items at random places from a list, without waiting for the read before.
- *Look up*: reads a record of 24 bytes at a random place and then the item at the row that's in it, as `Entity.Get` does in DNA. Both lie in that much memory together.
- *In order*: reads one item after the other.

| Memory | Reads | 16 KB pages |
| ---: | --- | ---: |
| 1 MB | Follow | 4.83 (4.82–4.87) |
| 1 MB | Follow, few pages at once | 4.82 (4.81–4.83) |
| 1 MB | List | 0.50 (0.50–0.51) |
| 1 MB | Look up | 0.91 (0.90–0.91) |
| 1 MB | In order | 0.31 (0.31–0.31) |
| 2 MB | Follow | 4.84 (4.83–5.91) |
| 2 MB | Follow, few pages at once | 4.84 (4.82–5.92) |
| 2 MB | List | 0.55 (0.55–0.56) |
| 2 MB | Look up | 1.01 (0.99–1.02) |
| 2 MB | In order | 0.31 (0.30–0.31) |
| 4 MB | Follow | 7.04 (6.77–7.08) |
| 4 MB | Follow, few pages at once | 5.98 (4.91–6.02) |
| 4 MB | List | 0.58 (0.57–0.58) |
| 4 MB | Look up | 1.05 (1.04–1.05) |
| 4 MB | In order | 0.30 (0.30–0.32) |
| 8 MB | Follow | 6.72 (6.68–7.57) |
| 8 MB | Follow, few pages at once | 4.96 (4.93–5.99) |
| 8 MB | List | 0.58 (0.57–0.59) |
| 8 MB | Look up | 1.06 (1.06–1.07) |
| 8 MB | In order | 0.30 (0.30–0.30) |
| 16 MB | Follow | 15.1 (13.8–15.4) |
| 16 MB | Follow, few pages at once | 17.0 (16.2–17.7) |
| 16 MB | List | 0.63 (0.60–0.69) |
| 16 MB | Look up | 1.10 (1.09–1.22) |
| 16 MB | In order | 0.30 (0.30–0.31) |
| 32 MB | Follow | 67.9 (66.0–72.1) |
| 32 MB | Follow, few pages at once | 58.1 (52.5–65.2) |
| 32 MB | List | 1.71 (1.63–1.92) |
| 32 MB | Look up | 3.45 (3.28–3.48) |
| 32 MB | In order | 0.30 (0.30–0.31) |
| 64 MB | Follow | 93.0 (92.5–93.4) |
| 64 MB | Follow, few pages at once | 89.6 (89.6–90.1) |
| 64 MB | List | 2.42 (2.39–2.43) |
| 64 MB | Look up | 4.97 (4.90–5.11) |
| 64 MB | In order | 0.31 (0.30–0.31) |
| 256 MB | Follow | 97.7 (97.4–99.0) |
| 256 MB | Follow, few pages at once | 90.5 (90.2–90.9) |
| 256 MB | List | 3.19 (3.16–3.36) |
| 256 MB | Look up | 6.41 (6.38–6.55) |
| 256 MB | In order | 0.31 (0.30–0.31) |

## Slow memory, after them

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 16 KB pages | 0.56 (0.52–0.58) | 0 of 480 |

## New memory

In nanoseconds for each item of 16 bytes that's written in order. *New* is the first time, when the operating system has to find a page and clear it. In brackets are the least and the most of 7 groups of rounds.

| Memory | Write | 16 KB pages |
| ---: | --- | ---: |
| 2 MB | New, with asking for it | 0.83 (0.82–0.91) |
| 2 MB | Again | 0.25 (0.25–0.25) |
| 2 MB | Giving it back | 0.05 (0.05–0.06) |
| 16 MB | New, with asking for it | 0.84 (0.84–0.90) |
| 16 MB | Again | 0.25 (0.25–0.26) |
| 16 MB | Giving it back | 0.05 (0.05–0.07) |
| 64 MB | New, with asking for it | 0.85 (0.84–0.86) |
| 64 MB | Again | 0.25 (0.25–0.25) |
| 64 MB | Giving it back | 0.06 (0.05–0.06) |

## An array that grows

It grows as an `ArrayDynamic` in DNA does: it reserves 2 GB of addresses, starts with one page, and doubles what it has, up to 1 MB at once. In nanoseconds for each item of 16 bytes, with reserving and giving back. In brackets are the least and the most of 7 groups of rounds.

| Items | 16 KB pages |
| ---: | ---: |
| 1,000 | 6.50 (5.90–7.10) |
| 10,000 | 1.87 (1.78–1.93) |
| 100,000 | 1.18 (1.15–1.23) |
| 1,000,000 | 1.12 (1.11–1.15) |
