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
| 32 | Follow | 0.70 (0.69–0.71) | 0.70 (0.69–0.73) | 0.69 (0.68–0.71) | 0.69 (0.68–0.70) |
| 32 | List | 0.30 (0.30–0.31) | 0.30 (0.30–0.32) | 0.29 (0.29–0.30) | 0.30 (0.30–0.30) |
| 64 | Follow | 0.70 (0.69–0.73) | 0.70 (0.69–0.72) | 0.73 (0.68–0.76) | 0.71 (0.68–0.73) |
| 64 | List | 0.30 (0.30–0.30) | 0.30 (0.30–0.30) | 0.30 (0.30–0.30) | 0.30 (0.30–0.30) |
| 128 | Follow | 0.69 (0.68–0.73) | 0.69 (0.67–0.70) | 0.95 (0.93–0.97) | 0.90 (0.87–0.92) |
| 128 | List | 0.30 (0.29–0.30) | 0.30 (0.30–0.30) | 0.31 (0.28–0.31) | 0.30 (0.29–0.31) |
| 256 | Follow | 0.69 (0.68–0.70) | 2.05 (2.04–2.07) | 2.09 (2.06–2.11) | 2.02 (2.02–2.05) |
| 256 | List | 0.29 (0.29–0.30) | 0.34 (0.33–0.35) | 0.34 (0.33–0.35) | 0.34 (0.33–0.35) |
| 512 | Follow | 0.70 (0.69–0.71) | 2.06 (2.05–2.06) | 2.11 (2.10–2.12) | 2.09 (2.06–2.10) |
| 512 | List | 0.30 (0.30–0.31) | 0.41 (0.40–0.42) | 0.42 (0.41–0.43) | 0.42 (0.42–0.43) |
| 1,024 | Follow | 0.70 (0.68–0.74) | 2.06 (2.04–2.07) | 3.21 (3.10–3.26) | 3.22 (3.17–3.52) |
| 1,024 | List | 0.36 (0.36–0.39) | 0.59 (0.56–0.60) | 0.59 (0.57–0.60) | 0.60 (0.57–0.61) |
| 2,048 | Follow | 4.70 (4.69–5.77) | 5.65 (5.52–6.33) | 5.67 (5.54–6.55) | 5.69 (5.58–6.47) |
| 2,048 | List | 0.52 (0.51–0.54) | 0.72 (0.68–0.75) | 0.72 (0.70–0.75) | 0.72 (0.71–0.75) |
| 4,096 | Follow | 5.88 (4.81–5.90) | 14.0 (12.1–14.2) | 27.6 (23.5–27.9) | 32.6 (29.9–32.9) |
| 4,096 | List | 0.64 (0.62–0.65) | 0.88 (0.85–0.90) | 1.30 (1.19–1.32) | 1.72 (1.47–1.74) |

## Slow memory, before the reads of an array

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 4 KB pages | 0.63 (0.58–0.65) | 0 of 480 |

## Reads of an array

In nanoseconds for each read: the middle one of the rounds, with the least and the most. Each round takes new memory. Items have 16 bytes. A difference is bold if the slowest round of one was faster than the fastest of the other.

- *Follow*: each read needs the one before, in a random order.
- *Follow, few pages at once*: the same, but it stays in 2 MB for a while, so that a page is found once for several reads. Where the system has no pages of 2 MB, this estimates what they'd give from 64 MB on. Near the size of the last cache, the order alone changes the times.
- *List*: reads items at random places from a list, without waiting for the read before.
- *Look up*: reads a record of 24 bytes at a random place and then the item at the row that's in it, as `Entity.Get` does in DNA. Both lie in that much memory together.
- *In order*: reads one item after the other.

| Memory | Reads | 4 KB pages |
| ---: | --- | ---: |
| 1 MB | Follow | 5.99 (5.98–6.00) |
| 1 MB | Follow, few pages at once | 6.23 (6.22–6.25) |
| 1 MB | List | 0.57 (0.56–0.58) |
| 1 MB | Look up | 1.05 (1.05–1.06) |
| 1 MB | In order | 0.29 (0.29–0.29) |
| 2 MB | Follow | 6.68 (6.66–6.77) |
| 2 MB | Follow, few pages at once | 6.75 (6.74–6.84) |
| 2 MB | List | 0.61 (0.60–0.62) |
| 2 MB | Look up | 1.18 (1.17–1.20) |
| 2 MB | In order | 0.29 (0.29–0.29) |
| 4 MB | Follow | 7.00 (6.95–11.9) |
| 4 MB | Follow, few pages at once | 6.81 (6.76–9.08) |
| 4 MB | List | 0.62 (0.62–0.63) |
| 4 MB | Look up | 1.23 (1.15–1.25) |
| 4 MB | In order | 0.29 (0.28–0.35) |
| 8 MB | Follow | 7.77 (7.04–9.34) |
| 8 MB | Follow, few pages at once | 7.96 (6.78–40.0) |
| 8 MB | List | 0.66 (0.60–0.73) |
| 8 MB | Look up | 1.27 (1.26–1.34) |
| 8 MB | In order | 0.29 (0.28–0.30) |
| 16 MB | Follow | 17.9 (16.0–34.0) |
| 16 MB | Follow, few pages at once | 19.4 (18.6–24.0) |
| 16 MB | List | 0.82 (0.81–0.87) |
| 16 MB | Look up | 1.58 (1.51–1.64) |
| 16 MB | In order | 0.29 (0.28–0.30) |
| 32 MB | Follow | 76.6 (71.4–88.4) |
| 32 MB | Follow, few pages at once | 83.8 (73.9–92.8) |
| 32 MB | List | 2.27 (2.21–2.42) |
| 32 MB | Look up | 4.54 (4.25–5.26) |
| 32 MB | In order | 0.29 (0.29–0.31) |
| 64 MB | Follow | 95.2 (94.1–96.6) |
| 64 MB | Follow, few pages at once | 92.6 (91.8–95.9) |
| 64 MB | List | 2.94 (2.89–3.22) |
| 64 MB | Look up | 6.39 (6.12–6.83) |
| 64 MB | In order | 0.29 (0.29–0.30) |
| 256 MB | Follow | 102.4 (99.4–104.9) |
| 256 MB | Follow, few pages at once | 94.2 (94.0–97.8) |
| 256 MB | List | 3.51 (3.45–3.73) |
| 256 MB | Look up | 7.51 (7.38–8.06) |
| 256 MB | In order | 0.29 (0.29–0.31) |

## Slow memory, after them

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 4 KB pages | 0.61 (0.55–0.68) | 0 of 480 |

## New memory

In nanoseconds for each item of 16 bytes that's written in order. *New* is the first time, when the operating system has to find a page and clear it. In brackets are the least and the most of 7 groups of rounds.

| Memory | Write | 4 KB pages |
| ---: | --- | ---: |
| 2 MB | New, with asking for it | 2.51 (2.49–2.58) |
| 2 MB | Again | 0.31 (0.30–0.32) |
| 2 MB | Giving it back | 0.15 (0.14–0.16) |
| 16 MB | New, with asking for it | 2.57 (2.51–2.67) |
| 16 MB | Again | 0.32 (0.31–0.32) |
| 16 MB | Giving it back | 0.18 (0.17–0.19) |
| 64 MB | New, with asking for it | 2.63 (2.60–2.98) |
| 64 MB | Again | 0.39 (0.39–0.50) |
| 64 MB | Giving it back | 0.21 (0.19–0.32) |

## An array that grows

It grows as an `ArrayDynamic` in DNA does: it reserves 2 GB of addresses, starts with one page, and doubles what it has, up to 1 MB at once. In nanoseconds for each item of 16 bytes, with reserving and giving back. In brackets are the least and the most of 7 groups of rounds.

| Items | 4 KB pages |
| ---: | ---: |
| 1,000 | 11.6 (11.0–11.6) |
| 10,000 | 4.64 (4.60–4.68) |
| 100,000 | 3.68 (3.59–3.71) |
| 1,000,000 | 3.67 (3.59–3.71) |
