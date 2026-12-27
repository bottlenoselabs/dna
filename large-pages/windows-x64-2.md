# Larger pages of memory

- Computer: AMD64 Family 23 Model 113 Stepping 0, AuthenticAMD, Microsoft Windows 10.0.26300, X64.
- It has run for 88 hours. The longer a computer runs, the fewer large pages it can give.
- Windows runs on its hypervisor, as it does with "Memory integrity" on. Finding a page takes longer then, so larger pages help more than without it.
- An ordinary page has 4 KB.

## What the operating system gives

- This program doesn't have the right "Lock pages in memory", which pages of 2 MB need: error 1300 (Not all privileges or groups referenced are assigned to the caller.). `README.md` says how to get it.
- 4 KB pages: given. Of 32 pieces of 64 KB, one write brought all 16 pages of 0, and only 1 page of 32.
- 64 KB pages: given. Of 32 pieces of 64 KB, one write brought all 16 pages of 32, and only 1 page of 0.
- 2 MB pages, 64 MB at once: refused, error 1314 (A required privilege is not held by the client.).
- 2 MB pages: refused, error 1314 (A required privilege is not held by the client.).
- The hint for 64 KB pages, given to the older `VirtualAlloc` for 32 GB of addresses, as the trial in DNA does: accepted.
  - 64 KB of it: given. One write brought 16 of its 16 pieces of 4 KB, 0 of them in a large page. All 16 mean that Windows followed the hint, and 1 that it didn't.
  - Giving half of these 64 KB back: works, as `Destroy` in DNA needs.
  - Only 4 KB of it: given, as the first page of a stack needs.
- One 2 MB page inside a larger reservation: not tried, because this program doesn't have the right.

## One read on each page

Reads of the same number of cache lines, in a random order. In nanoseconds for each read: the middle one of the rounds, with the least and the most.

- *Follow*: each read needs the one before. *List*: it doesn't, so the CPU works on several at once.
- *Packed*: the lines lie next to each other, so there are few pages to find.
- *Neighbours*: each line is on a page of its own, and these pages lie next to each other. What's more than in *packed* is what finding the pages costs.
- *2 GB apart*: the same, but each page is in a reservation of its own, as the first items of many arrays are in DNA. *64 MB apart* is what `MaximumStackBytes` at 64 MB would give.

| Lines | Reads | Packed | Neighbours, 4 KB pages | Neighbours, 64 KB pages | 64 MB apart, 4 KB pages | 2 GB apart, 4 KB pages |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 32 | Follow | 0.97 (0.96–0.98) | 0.97 (0.96–0.99) | 0.96 (0.96–0.97) | 0.96 (0.96–0.97) | 0.96 (0.96–0.96) |
| 32 | List | 0.62 (0.61–0.63) | 0.62 (0.61–0.63) | 0.61 (0.61–0.62) | 0.62 (0.61–0.62) | 0.61 (0.61–0.63) |
| 64 | Follow | 0.96 (0.96–0.97) | 0.96 (0.96–0.97) | 0.96 (0.95–0.96) | 0.96 (0.96–1.09) | 0.96 (0.96–0.97) |
| 64 | List | 0.62 (0.61–0.62) | 0.62 (0.62–0.64) | 0.61 (0.61–0.62) | 0.62 (0.61–0.64) | 0.62 (0.61–0.62) |
| 128 | Follow | 0.96 (0.96–0.97) | 2.61 (2.54–2.64) | 0.97 (0.96–0.98) | 2.64 (2.63–2.66) | 2.64 (2.63–2.66) |
| 128 | List | 0.62 (0.61–0.63) | 0.64 (0.63–0.65) | 0.62 (0.62–0.64) | 0.64 (0.64–0.64) | 0.64 (0.64–0.65) |
| 256 | Follow | 0.96 (0.96–0.97) | 2.61 (2.53–2.65) | 0.96 (0.96–0.98) | 2.67 (2.65–2.67) | 2.66 (2.66–2.68) |
| 256 | List | 0.62 (0.61–0.64) | 0.65 (0.64–0.66) | 0.62 (0.62–0.63) | 0.66 (0.65–0.66) | 0.66 (0.66–0.67) |
| 512 | Follow | 0.96 (0.95–1.00) | 2.46 (2.37–2.50) | 1.94 (1.93–1.99) | 2.75 (2.73–2.93) | 2.94 (2.88–2.99) |
| 512 | List | 0.62 (0.62–0.63) | 0.68 (0.67–0.70) | 0.67 (0.66–0.67) | 0.68 (0.68–0.69) | 0.69 (0.69–0.70) |
| 1,024 | Follow | 2.32 (2.31–2.36) | 4.43 (4.33–4.48) | 4.23 (4.22–4.25) | 4.91 (4.83–5.10) | 4.87 (4.79–5.27) |
| 1,024 | List | 0.83 (0.82–0.85) | 0.73 (0.72–0.73) | 0.72 (0.71–0.73) | 0.73 (0.72–0.74) | 0.73 (0.73–0.74) |
| 2,048 | Follow | 2.67 (2.66–2.68) | 4.45 (4.44–4.50) | 4.41 (4.40–4.42) | 27.9 (27.6–28.5) | 38.3 (37.9–38.9) |
| 2,048 | List | 0.96 (0.96–0.97) | 0.78 (0.77–0.79) | 0.78 (0.76–0.83) | 6.54 (6.49–6.66) | 8.49 (8.42–8.62) |
| 4,096 | Follow | 2.84 (2.83–2.93) | 4.72 (4.69–4.83) | 4.53 (4.49–4.60) | 51.0 (50.9–51.4) | 58.7 (58.7–59.1) |
| 4,096 | List | 1.07 (1.07–1.30) | 0.94 (0.93–1.00) | 0.92 (0.91–0.97) | 14.4 (14.3–14.4) | 17.3 (17.3–17.4) |

## Slow memory, before the reads of an array

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 4 KB pages | 0.90 (0.88–1.12) | 0 of 480 |
| 64 KB pages | 0.89 (0.88–1.43) | 1 of 480 |

## Reads of an array

In nanoseconds for each read: the middle one of the rounds, with the least and the most. Each round takes new memory. Items have 16 bytes. A difference is bold if the slowest round of one was faster than the fastest of the other.

- *Follow*: each read needs the one before, in a random order.
- *Follow, few pages at once*: the same, but it stays in 2 MB for a while, so that a page is found once for several reads. Where the system has no pages of 2 MB, this estimates what they'd give from 64 MB on. Near the size of the last cache, the order alone changes the times.
- *List*: reads items at random places from a list, without waiting for the read before.
- *Look up*: reads a record of 24 bytes at a random place and then the item at the row that's in it, as `Entity.Get` does in DNA. Both lie in that much memory together.
- *In order*: reads one item after the other.

| Memory | Reads | 4 KB pages | 64 KB pages | 64 KB pages against 4 KB pages |
| ---: | --- | ---: | ---: | ---: |
| 1 MB | Follow | 8.51 (8.47–8.86) | 7.60 (7.59–7.70) | **-11 %** |
| 1 MB | Follow, few pages at once | 8.59 (8.23–8.72) | 7.99 (7.98–8.02) | **-7 %** |
| 1 MB | List | 0.88 (0.86–0.91) | 0.84 (0.84–0.85) | **-4 %** |
| 1 MB | Look up | 1.69 (1.67–1.73) | 1.62 (1.62–1.63) | **-4 %** |
| 1 MB | In order | 0.61 (0.60–0.61) | 0.61 (0.60–0.61) | 0 % |
| 2 MB | Follow | 9.73 (9.37–9.84) | 9.31 (9.30–9.95) | -4 % |
| 2 MB | Follow, few pages at once | 10.1 (9.92–10.2) | 9.88 (9.88–9.94) | -2 % |
| 2 MB | List | 0.92 (0.91–0.92) | 0.91 (0.91–0.92) | -1 % |
| 2 MB | Look up | 1.87 (1.84–1.97) | 1.84 (1.83–1.89) | -1 % |
| 2 MB | In order | 0.61 (0.60–0.61) | 0.61 (0.60–0.61) | 0 % |
| 4 MB | Follow | 10.2 (10.2–10.4) | 10.1 (10.1–10.2) | **-1 %** |
| 4 MB | Follow, few pages at once | 10.1 (10.1–10.2) | 10.0 (10.00–10.2) | -1 % |
| 4 MB | List | 0.96 (0.95–1.00) | 0.96 (0.95–1.09) | 0 % |
| 4 MB | Look up | 1.92 (1.92–2.15) | 1.92 (1.92–2.00) | 0 % |
| 4 MB | In order | 0.61 (0.61–0.61) | 0.61 (0.61–0.61) | 0 % |
| 8 MB | Follow | 10.6 (10.6–10.9) | 10.6 (10.5–14.0) | 0 % |
| 8 MB | Follow, few pages at once | 10.2 (10.1–10.7) | 10.1 (10.1–20.8) | -1 % |
| 8 MB | List | 1.00 (0.99–1.13) | 1.00 (0.98–1.18) | -1 % |
| 8 MB | Look up | 1.95 (1.95–2.17) | 1.96 (1.95–2.54) | 0 % |
| 8 MB | In order | 0.61 (0.60–0.62) | 0.61 (0.60–0.61) | 0 % |
| 16 MB | Follow | 34.5 (29.3–40.0) | 35.3 (28.0–38.7) | +2 % |
| 16 MB | Follow, few pages at once | 44.6 (36.9–48.3) | 34.7 (28.6–45.0) | -22 % |
| 16 MB | List | 3.94 (3.76–4.40) | 3.91 (3.68–4.52) | -1 % |
| 16 MB | Look up | 6.59 (6.33–7.82) | 5.83 (5.51–6.18) | **-12 %** |
| 16 MB | In order | 0.77 (0.70–0.78) | 0.71 (0.67–0.83) | -7 % |
| 32 MB | Follow | 68.9 (68.1–70.8) | 68.1 (67.1–69.0) | -1 % |
| 32 MB | Follow, few pages at once | 64.6 (64.0–68.8) | 64.6 (64.0–65.6) | 0 % |
| 32 MB | List | 5.45 (5.29–5.64) | 5.41 (5.28–5.59) | -1 % |
| 32 MB | Look up | 11.7 (11.5–12.1) | 11.6 (11.4–13.1) | -1 % |
| 32 MB | In order | 0.89 (0.87–0.92) | 0.88 (0.87–0.91) | -1 % |
| 64 MB | Follow | 79.2 (78.9–79.7) | 78.8 (78.6–79.4) | 0 % |
| 64 MB | Follow, few pages at once | 71.1 (70.0–75.5) | 70.0 (69.6–71.4) | -1 % |
| 64 MB | List | 6.41 (6.28–7.00) | 6.34 (6.31–6.88) | -1 % |
| 64 MB | Look up | 13.9 (13.8–14.8) | 13.8 (13.7–14.1) | 0 % |
| 64 MB | In order | 0.88 (0.87–0.99) | 0.88 (0.87–0.95) | 0 % |
| 256 MB | Follow | 92.1 (91.9–92.5) | 92.1 (91.8–92.4) | 0 % |
| 256 MB | Follow, few pages at once | 77.3 (77.1–79.0) | 77.3 (77.2–78.1) | 0 % |
| 256 MB | List | 8.10 (8.06–8.14) | 8.09 (8.04–8.35) | 0 % |
| 256 MB | Look up | 16.8 (16.7–17.3) | 16.8 (16.7–19.0) | 0 % |
| 256 MB | In order | 0.90 (0.88–0.91) | 0.88 (0.88–0.90) | -2 % |

## Slow memory, after them

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 4 KB pages | 0.90 (0.88–2.63) | 7 of 480 |
| 64 KB pages | 0.89 (0.88–1.77) | 17 of 480 |

## New memory

In nanoseconds for each item of 16 bytes that's written in order. *New* is the first time, when the operating system has to find a page and clear it. In brackets are the least and the most of 7 groups of rounds.

| Memory | Write | 4 KB pages | 64 KB pages | 64 KB pages against 4 KB pages |
| ---: | --- | ---: | ---: | ---: |
| 2 MB | New, with asking for it | 1.89 (1.88–1.93) | 1.83 (1.55–1.91) | -3 % |
| 2 MB | Again | 0.48 (0.48–0.49) | 0.48 (0.48–0.49) | 0 % |
| 2 MB | Giving it back | 0.51 (0.51–0.53) | 0.52 (0.51–0.53) | 0 % |
| 16 MB | New, with asking for it | 2.14 (2.08–2.32) | 1.66 (1.65–1.72) | **-22 %** |
| 16 MB | Again | 1.03 (0.97–1.18) | 0.87 (0.81–1.10) | -15 % |
| 16 MB | Giving it back | 0.61 (0.58–0.65) | 0.54 (0.53–0.61) | -11 % |
| 64 MB | New, with asking for it | 2.43 (2.34–2.47) | 2.03 (2.00–2.09) | **-16 %** |
| 64 MB | Again | 1.39 (1.37–1.46) | 1.41 (1.36–1.64) | +1 % |
| 64 MB | Giving it back | 0.62 (0.61–0.65) | 0.55 (0.54–0.57) | **-11 %** |

## An array that grows

It grows as an `ArrayDynamic` in DNA does: it reserves 2 GB of addresses, starts with one page, and doubles what it has, up to 1 MB at once. In nanoseconds for each item of 16 bytes, with reserving and giving back. In brackets are the least and the most of 7 groups of rounds.

| Items | 4 KB pages | 64 KB pages | 64 KB pages against 4 KB pages |
| ---: | ---: | ---: | ---: |
| 1,000 | 27.9 (27.7–28.3) | 42.7 (42.2–46.5) | **+53 %** |
| 10,000 | 6.47 (6.33–6.76) | 9.93 (9.40–10.2) | **+53 %** |
| 100,000 | 3.00 (2.87–3.10) | 2.87 (2.76–3.04) | -4 % |
| 1,000,000 | 2.74 (2.72–2.92) | 2.33 (2.27–2.45) | **-15 %** |
