# Larger pages of memory

- Computer: AMD64 Family 23 Model 113 Stepping 0, AuthenticAMD, Microsoft Windows 10.0.26300, X64.
- It has run for 87 hours. The longer a computer runs, the fewer large pages it can give.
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
| 32 | Follow | 0.98 (0.97–0.98) | 0.98 (0.97–1.00) | 0.98 (0.98–1.00) | 0.98 (0.98–1.00) | 0.99 (0.98–1.01) |
| 32 | List | 0.63 (0.62–0.66) | 0.63 (0.62–0.65) | 0.63 (0.62–0.63) | 0.63 (0.63–0.67) | 0.63 (0.63–0.69) |
| 64 | Follow | 0.98 (0.97–1.02) | 0.97 (0.96–0.98) | 0.98 (0.97–1.01) | 0.98 (0.97–1.00) | 0.98 (0.97–0.98) |
| 64 | List | 0.63 (0.62–0.71) | 0.63 (0.62–0.63) | 0.63 (0.62–0.67) | 0.63 (0.62–0.65) | 0.63 (0.62–0.71) |
| 128 | Follow | 0.97 (0.96–0.99) | 2.64 (2.57–2.65) | 0.96 (0.96–0.98) | 2.67 (2.64–2.69) | 2.66 (2.64–2.67) |
| 128 | List | 0.62 (0.61–0.63) | 0.64 (0.63–0.67) | 0.62 (0.61–0.62) | 0.64 (0.64–0.65) | 0.64 (0.64–0.68) |
| 256 | Follow | 0.97 (0.96–0.98) | 2.55 (2.25–2.60) | 0.97 (0.96–1.00) | 2.68 (2.66–2.73) | 2.68 (2.66–2.73) |
| 256 | List | 0.62 (0.62–0.64) | 0.65 (0.63–0.65) | 0.62 (0.62–0.62) | 0.66 (0.66–0.69) | 0.66 (0.66–0.67) |
| 512 | Follow | 0.96 (0.96–1.01) | 2.57 (2.10–2.62) | 1.96 (1.94–2.18) | 2.93 (2.74–3.02) | 2.89 (2.88–3.04) |
| 512 | List | 0.63 (0.62–0.64) | 0.68 (0.67–0.73) | 0.67 (0.67–0.72) | 0.69 (0.68–0.74) | 0.69 (0.69–0.69) |
| 1,024 | Follow | 2.32 (2.32–2.35) | 4.42 (4.33–4.46) | 4.26 (4.22–4.26) | 4.99 (4.94–5.54) | 5.02 (4.91–5.10) |
| 1,024 | List | 0.79 (0.78–0.83) | 0.73 (0.72–0.76) | 0.72 (0.72–0.74) | 0.73 (0.73–0.74) | 0.73 (0.73–0.79) |
| 2,048 | Follow | 2.69 (2.66–2.75) | 4.53 (4.48–4.62) | 4.50 (4.41–4.57) | 30.8 (30.1–32.7) | 41.9 (41.2–42.9) |
| 2,048 | List | 1.02 (0.96–1.04) | 0.80 (0.78–0.91) | 0.79 (0.78–0.86) | 7.37 (7.13–7.49) | 9.53 (9.33–9.88) |
| 4,096 | Follow | 2.87 (2.83–2.95) | 4.80 (4.68–4.82) | 4.57 (4.51–4.73) | 51.9 (51.7–52.2) | 59.8 (59.7–60.9) |
| 4,096 | List | 1.07 (1.06–1.12) | 0.95 (0.95–0.96) | 0.93 (0.92–1.00) | 14.9 (14.8–15.0) | 18.0 (17.9–18.3) |

## Slow memory, before the reads of an array

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 4 KB pages | 0.90 (0.89–1.11) | 0 of 480 |
| 64 KB pages | 0.90 (0.88–1.03) | 0 of 480 |

## Reads of an array

In nanoseconds for each read: the middle one of the rounds, with the least and the most. Each round takes new memory. Items have 16 bytes. A difference is bold if the slowest round of one was faster than the fastest of the other.

- *Follow*: each read needs the one before, in a random order.
- *Follow, few pages at once*: the same, but it stays in 2 MB for a while, so that a page is found once for several reads. Where the system has no pages of 2 MB, this estimates what they'd give from 64 MB on. Near the size of the last cache, the order alone changes the times.
- *List*: reads items at random places from a list, without waiting for the read before.
- *Look up*: reads a record of 24 bytes at a random place and then the item at the row that's in it, as `Entity.Get` does in DNA. Both lie in that much memory together.
- *In order*: reads one item after the other.

| Memory | Reads | 4 KB pages | 64 KB pages | 64 KB pages against 4 KB pages |
| ---: | --- | ---: | ---: | ---: |
| 1 MB | Follow | 8.55 (8.48–8.63) | 7.63 (7.61–7.65) | **-11 %** |
| 1 MB | Follow, few pages at once | 8.65 (8.56–8.77) | 8.05 (8.03–8.15) | **-7 %** |
| 1 MB | List | 0.90 (0.88–0.95) | 0.84 (0.84–0.84) | **-7 %** |
| 1 MB | Look up | 1.69 (1.69–1.75) | 1.63 (1.62–1.64) | **-4 %** |
| 1 MB | In order | 0.61 (0.61–0.61) | 0.61 (0.61–0.62) | 0 % |
| 2 MB | Follow | 9.67 (9.53–9.80) | 9.36 (9.32–9.51) | **-3 %** |
| 2 MB | Follow, few pages at once | 10.1 (9.96–10.2) | 9.91 (9.91–9.96) | **-2 %** |
| 2 MB | List | 0.92 (0.92–1.00) | 0.92 (0.91–0.92) | 0 % |
| 2 MB | Look up | 1.85 (1.85–2.66) | 1.84 (1.84–1.91) | -1 % |
| 2 MB | In order | 0.61 (0.60–0.61) | 0.61 (0.60–0.61) | +1 % |
| 4 MB | Follow | 10.3 (10.3–10.9) | 10.2 (10.2–10.3) | **-1 %** |
| 4 MB | Follow, few pages at once | 10.2 (10.1–10.2) | 10.1 (10.0–10.1) | -1 % |
| 4 MB | List | 0.96 (0.95–1.03) | 0.95 (0.95–0.97) | -1 % |
| 4 MB | Look up | 1.93 (1.93–1.99) | 1.94 (1.91–1.96) | +1 % |
| 4 MB | In order | 0.61 (0.61–0.62) | 0.61 (0.61–0.62) | 0 % |
| 8 MB | Follow | 17.2 (17.0–20.1) | 18.2 (17.2–20.6) | +6 % |
| 8 MB | Follow, few pages at once | 15.7 (15.4–16.6) | 16.2 (15.2–17.4) | +3 % |
| 8 MB | List | 2.73 (2.57–2.89) | 2.75 (2.63–3.07) | +1 % |
| 8 MB | Look up | 4.92 (4.67–5.02) | 5.03 (4.72–5.31) | +2 % |
| 8 MB | In order | 0.64 (0.64–0.65) | 0.64 (0.63–0.65) | -1 % |
| 16 MB | Follow | 40.4 (34.9–47.2) | 36.3 (33.0–38.5) | -10 % |
| 16 MB | Follow, few pages at once | 42.8 (35.9–44.5) | 44.0 (34.6–52.3) | +3 % |
| 16 MB | List | 4.24 (4.08–4.54) | 4.20 (3.98–5.06) | -1 % |
| 16 MB | Look up | 7.01 (6.92–8.11) | 6.83 (6.53–7.16) | -3 % |
| 16 MB | In order | 0.75 (0.73–0.88) | 0.73 (0.71–0.83) | -3 % |
| 32 MB | Follow | 69.7 (69.0–74.9) | 69.3 (68.3–72.7) | -1 % |
| 32 MB | Follow, few pages at once | 65.1 (64.5–71.4) | 65.3 (64.4–70.6) | 0 % |
| 32 MB | List | 5.49 (5.40–6.26) | 5.70 (5.35–6.44) | +4 % |
| 32 MB | Look up | 11.8 (11.6–13.6) | 11.6 (11.5–13.6) | -1 % |
| 32 MB | In order | 0.90 (0.87–0.98) | 0.89 (0.88–1.07) | -1 % |
| 64 MB | Follow | 79.3 (78.8–81.9) | 79.3 (78.5–83.1) | 0 % |
| 64 MB | Follow, few pages at once | 70.7 (70.1–71.2) | 70.5 (69.7–73.5) | 0 % |
| 64 MB | List | 6.36 (6.22–6.55) | 6.36 (6.27–8.33) | 0 % |
| 64 MB | Look up | 13.9 (13.7–15.2) | 14.1 (13.7–17.0) | +1 % |
| 64 MB | In order | 0.88 (0.87–0.92) | 0.90 (0.87–0.93) | +2 % |
| 256 MB | Follow | 92.4 (92.0–93.1) | 92.5 (92.1–95.3) | 0 % |
| 256 MB | Follow, few pages at once | 77.5 (77.2–78.4) | 77.5 (77.4–78.0) | 0 % |
| 256 MB | List | 7.94 (7.89–7.99) | 7.90 (7.82–9.56) | -1 % |
| 256 MB | Look up | 16.6 (16.5–16.9) | 16.5 (16.5–19.7) | 0 % |
| 256 MB | In order | 0.90 (0.89–0.91) | 0.89 (0.88–0.89) | **-1 %** |

## Slow memory, after them

Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory 30 times, reads items in a random order in 2 MB of it, at 16 places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in "Reads of an array".

| Memory | Nanoseconds for each read | Slow places |
| --- | ---: | ---: |
| 4 KB pages | 0.90 (0.88–1.14) | 0 of 480 |
| 64 KB pages | 0.89 (0.88–1.79) | 2 of 480 |

## New memory

In nanoseconds for each item of 16 bytes that's written in order. *New* is the first time, when the operating system has to find a page and clear it. In brackets are the least and the most of 7 groups of rounds.

| Memory | Write | 4 KB pages | 64 KB pages | 64 KB pages against 4 KB pages |
| ---: | --- | ---: | ---: | ---: |
| 2 MB | New, with asking for it | 1.92 (1.88–2.09) | 1.80 (1.55–2.04) | -6 % |
| 2 MB | Again | 0.48 (0.48–0.50) | 0.48 (0.48–0.49) | 0 % |
| 2 MB | Giving it back | 0.54 (0.53–0.56) | 0.54 (0.53–0.56) | +1 % |
| 16 MB | New, with asking for it | 2.17 (2.08–2.25) | 1.66 (1.66–1.70) | **-23 %** |
| 16 MB | Again | 1.19 (1.01–1.32) | 0.93 (0.85–0.98) | **-22 %** |
| 16 MB | Giving it back | 0.61 (0.58–0.66) | 0.54 (0.53–0.55) | **-12 %** |
| 64 MB | New, with asking for it | 2.43 (2.38–2.51) | 2.06 (2.01–2.13) | **-15 %** |
| 64 MB | Again | 1.41 (1.38–1.46) | 1.42 (1.38–1.47) | 0 % |
| 64 MB | Giving it back | 0.61 (0.57–0.65) | 0.54 (0.54–0.57) | **-11 %** |

## An array that grows

It grows as an `ArrayDynamic` in DNA does: it reserves 2 GB of addresses, starts with one page, and doubles what it has, up to 1 MB at once. In nanoseconds for each item of 16 bytes, with reserving and giving back. In brackets are the least and the most of 7 groups of rounds.

| Items | 4 KB pages | 64 KB pages | 64 KB pages against 4 KB pages |
| ---: | ---: | ---: | ---: |
| 1,000 | 28.1 (27.8–28.2) | 45.3 (44.5–47.3) | **+61 %** |
| 10,000 | 6.87 (6.58–7.65) | 11.1 (9.65–11.7) | **+61 %** |
| 100,000 | 3.64 (3.16–5.09) | 3.73 (3.12–4.13) | +3 % |
| 1,000,000 | 3.22 (2.97–3.36) | 2.78 (2.48–2.90) | **-13 %** |
