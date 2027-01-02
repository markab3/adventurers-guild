# Portrait sources

54 square PNGs sliced by the concierge from the owner's six 3x3 sheets (owner statement 2026-12-28, see docs/features/characters.md). Copied unchanged at native size (no scaling); `portrait_NN.png` is portrait id NN.

**Owner-supplied art.** Provenance (owner statement, 2026-12-28, verbatim): "These were generated on chatgpt and Gemini". Owner detail (verbatim): "All female portraits and all sets of 9 where someone is holding a dagger came from Gemini (this is 4 sets). The rest (all male - 2 sets) were from chatgpt".

Tool per set, per the owner: Gemini = set1, set2, set3, set5 (portrait ids 1-27 and 37-45); ChatGPT = set4, set6 (portrait ids 28-36 and 46-54). The owner described the sets but did not name set numbers; the mapping of set numbers was done by the concierge from the owner's description, matching the owner's counts (4 and 2) and the file properties (Gemini sheets 1024 px wide, 322 px tiles; ChatGPT sheets 1254 px wide, about 400 px tiles).

The actual provider terms and store rules were looked up on 2026-12-29 and are quoted, with sources, in [docs/notes/terms-and-store-rules.md](../../../docs/notes/terms-and-store-rules.md). That note is a research summary, not legal advice, and concludes nothing about what is allowed.

**Gender of each portrait** (added 2027-01-01): in `game/data/portrait_gender.json`, with a table and the provenance of every value in [docs/features/characters.md](../../../docs/features/characters.md) ("Portrait gender table"). Owner statement (2027-01-01), verbatim: "All sets of 9 were either male or female entirely. None were mixed. All chatgpt sets were male. All Gemini sets without a dagger are female. One set with a dagger was male while the other was female." So ids 1-27 (sets 1, 2, 3) are female and ids 28-54 (sets 4, 5, 6) are male. The owner did not say which Gemini dagger set is female: **the concierge matched them from the images, set 3 (ids 19-27) female and set 5 (ids 37-45) male, and the image reading agreed on all nine of each. That match is open for the owner to confirm** ([open-questions.md](../../../docs/notes/open-questions.md) item 1e). The file is used to pick a first name that matches the portrait.

No licence or copyright status is asserted here. The licence and ownership terms, store disclosure rules for AI-generated content, and the fact that the repository is public are open questions for the owner (docs/notes/open-questions.md).

| Portrait id | File | Source slice | Size (px) | Bytes |
|---|---|---|---|---|
| 1 | portrait_01.png | set1_1.png (sheet 1, tile 1, row-major) | 322x322 | 170267 |
| 2 | portrait_02.png | set1_2.png (sheet 1, tile 2, row-major) | 322x322 | 126290 |
| 3 | portrait_03.png | set1_3.png (sheet 1, tile 3, row-major) | 322x322 | 153274 |
| 4 | portrait_04.png | set1_4.png (sheet 1, tile 4, row-major) | 322x322 | 144462 |
| 5 | portrait_05.png | set1_5.png (sheet 1, tile 5, row-major) | 324x324 | 168745 |
| 6 | portrait_06.png | set1_6.png (sheet 1, tile 6, row-major) | 324x324 | 128178 |
| 7 | portrait_07.png | set1_7.png (sheet 1, tile 7, row-major) | 322x322 | 174674 |
| 8 | portrait_08.png | set1_8.png (sheet 1, tile 8, row-major) | 324x324 | 140409 |
| 9 | portrait_09.png | set1_9.png (sheet 1, tile 9, row-major) | 324x324 | 156749 |
| 10 | portrait_10.png | set2_1.png (sheet 2, tile 1, row-major) | 322x322 | 153191 |
| 11 | portrait_11.png | set2_2.png (sheet 2, tile 2, row-major) | 322x322 | 122111 |
| 12 | portrait_12.png | set2_3.png (sheet 2, tile 3, row-major) | 322x322 | 168304 |
| 13 | portrait_13.png | set2_4.png (sheet 2, tile 4, row-major) | 322x322 | 135183 |
| 14 | portrait_14.png | set2_5.png (sheet 2, tile 5, row-major) | 324x324 | 173153 |
| 15 | portrait_15.png | set2_6.png (sheet 2, tile 6, row-major) | 324x324 | 132496 |
| 16 | portrait_16.png | set2_7.png (sheet 2, tile 7, row-major) | 322x322 | 165870 |
| 17 | portrait_17.png | set2_8.png (sheet 2, tile 8, row-major) | 324x324 | 142657 |
| 18 | portrait_18.png | set2_9.png (sheet 2, tile 9, row-major) | 324x324 | 158880 |
| 19 | portrait_19.png | set3_1.png (sheet 3, tile 1, row-major) | 322x322 | 159336 |
| 20 | portrait_20.png | set3_2.png (sheet 3, tile 2, row-major) | 322x322 | 161964 |
| 21 | portrait_21.png | set3_3.png (sheet 3, tile 3, row-major) | 322x322 | 157868 |
| 22 | portrait_22.png | set3_4.png (sheet 3, tile 4, row-major) | 322x322 | 160955 |
| 23 | portrait_23.png | set3_5.png (sheet 3, tile 5, row-major) | 324x324 | 134243 |
| 24 | portrait_24.png | set3_6.png (sheet 3, tile 6, row-major) | 324x324 | 159647 |
| 25 | portrait_25.png | set3_7.png (sheet 3, tile 7, row-major) | 322x322 | 175648 |
| 26 | portrait_26.png | set3_8.png (sheet 3, tile 8, row-major) | 324x324 | 140165 |
| 27 | portrait_27.png | set3_9.png (sheet 3, tile 9, row-major) | 324x324 | 173463 |
| 28 | portrait_28.png | set4_1.png (sheet 4, tile 1, row-major) | 398x398 | 244263 |
| 29 | portrait_29.png | set4_2.png (sheet 4, tile 2, row-major) | 398x398 | 246945 |
| 30 | portrait_30.png | set4_3.png (sheet 4, tile 3, row-major) | 398x398 | 226012 |
| 31 | portrait_31.png | set4_4.png (sheet 4, tile 4, row-major) | 398x398 | 243439 |
| 32 | portrait_32.png | set4_5.png (sheet 4, tile 5, row-major) | 400x400 | 236419 |
| 33 | portrait_33.png | set4_6.png (sheet 4, tile 6, row-major) | 399x399 | 220261 |
| 34 | portrait_34.png | set4_7.png (sheet 4, tile 7, row-major) | 398x398 | 243639 |
| 35 | portrait_35.png | set4_8.png (sheet 4, tile 8, row-major) | 399x399 | 235331 |
| 36 | portrait_36.png | set4_9.png (sheet 4, tile 9, row-major) | 399x399 | 237984 |
| 37 | portrait_37.png | set5_1.png (sheet 5, tile 1, row-major) | 322x322 | 175350 |
| 38 | portrait_38.png | set5_2.png (sheet 5, tile 2, row-major) | 322x322 | 145423 |
| 39 | portrait_39.png | set5_3.png (sheet 5, tile 3, row-major) | 322x322 | 130245 |
| 40 | portrait_40.png | set5_4.png (sheet 5, tile 4, row-major) | 322x322 | 174119 |
| 41 | portrait_41.png | set5_5.png (sheet 5, tile 5, row-major) | 324x324 | 140276 |
| 42 | portrait_42.png | set5_6.png (sheet 5, tile 6, row-major) | 324x324 | 175580 |
| 43 | portrait_43.png | set5_7.png (sheet 5, tile 7, row-major) | 322x322 | 119631 |
| 44 | portrait_44.png | set5_8.png (sheet 5, tile 8, row-major) | 324x324 | 156068 |
| 45 | portrait_45.png | set5_9.png (sheet 5, tile 9, row-major) | 324x324 | 157480 |
| 46 | portrait_46.png | set6_1.png (sheet 6, tile 1, row-major) | 398x398 | 254430 |
| 47 | portrait_47.png | set6_2.png (sheet 6, tile 2, row-major) | 398x398 | 241574 |
| 48 | portrait_48.png | set6_3.png (sheet 6, tile 3, row-major) | 398x398 | 277419 |
| 49 | portrait_49.png | set6_4.png (sheet 6, tile 4, row-major) | 398x398 | 266358 |
| 50 | portrait_50.png | set6_5.png (sheet 6, tile 5, row-major) | 400x400 | 273354 |
| 51 | portrait_51.png | set6_6.png (sheet 6, tile 6, row-major) | 399x399 | 256454 |
| 52 | portrait_52.png | set6_7.png (sheet 6, tile 7, row-major) | 398x398 | 267802 |
| 53 | portrait_53.png | set6_8.png (sheet 6, tile 8, row-major) | 399x399 | 257472 |
| 54 | portrait_54.png | set6_9.png (sheet 6, tile 9, row-major) | 399x399 | 261253 |

## Owner-supplied note on Gemini images (2026-12-29)

On 2026-12-29 the owner pasted the text below, quoted verbatim (the owner's quotation marks omitted; each line is a separate paragraph here). **What it is:** the text is what the Gemini assistant said about its own images when the owner asked it. It is NOT the Gemini or Google terms of service, it is not legal advice, and it has not been checked against the terms of service or against any law. The repository asserts no licence or copyright status for any portrait, and this note does not change that. It says nothing about the ChatGPT sets (4 and 6). What is still open is in `docs/notes/open-questions.md` item 1e.

> For Gemini images:
>
> The images generated through this platform do not come with a standard commercial stock license (like Creative Commons or a traditional stock photography/illustration license).
>
> Here is how ownership and usage generally work for images generated with this AI assistant:
>
> 1. Ownership & Copyright
>
> No Copyright Claim by the AI: As the AI assistant, I do not claim any copyright, trademark, or ownership over these images.
>
> Public Domain / Uncopyrightable Status: Under current copyright laws in many jurisdictions (such as the US Copyright Office), raw AI-generated imagery without substantial human modification or authorship generally cannot be copyrighted. This means anyone can use the images, but you may not have exclusive legal ownership or copyright protection unless you significantly transform, edit, or incorporate them into a larger creative work.
>
> 2. How They Can Be Used
>
> Because there are no licensing restrictions from this service, you are generally free to use them in many ways:
>
> Personal & Hobbyist Projects: Ideal for tabletop RPGs (D&D, Pathfinder), character tokens, avatar icons, digital player sheets, gaming aids, world-building, and personal reference.
>
> Creative Inspiration & Concept Art: Reference material for authors, game designers, costume makers, and artists to use as character concept sheets.
>
> Non-Commercial & Community Projects: Modding games, fan-made adventures, digital art projects, and community gaming forums.
>
> Commercial Considerations: You can technically use them in commercial projects (such as indie games, self-published books, or digital assets), but keep in mind that since AI-generated outputs cannot be strictly copyrighted, competitors could theoretically use the same images, and platforms (like Steam, Kindle, or print-on-demand services) have their own varying policies regarding AI-generated art that you should check beforehand.

## Owner-supplied note on ChatGPT images (2026-12-29)

On 2026-12-29 the owner pasted the text below, quoted verbatim (the owner's quotation marks omitted; each line is a separate paragraph here). **What it is:** the text is what ChatGPT said about its own images when the owner asked it. It is NOT the OpenAI Terms of Use text, it is not legal advice, and it has not been checked against the OpenAI Terms of Use or against any law. The ChatGPT sets are set4 and set6 (portrait ids 28-36 and 46-54). The repository asserts no licence or copyright status for any portrait, and this note does not change that. What is still open is in `docs/notes/open-questions.md` item 1e.

> Chatgpt said:
>
> AI-generated image usage and licensing
>
> Commercial use is permitted. You can use generated images in commercial games, applications, websites, merchandise, and other products.
>
> Ownership: Under OpenAI's Terms of Use, you own the generated output to the extent permitted by applicable law.
>
> No royalties or attribution: No separate license purchase, royalty payments, or OpenAI attribution is required.
>
> Modification: You can crop, recolor, edit, and incorporate images into larger works.
>
> Copyright limitations: Purely AI-generated images generally aren't eligible for US copyright protection. Substantial human creative contributions may be protected.
>
> Exclusivity: Other people can independently generate similar images. You cannot necessarily prevent others from using visually similar artwork.
>
> Bottom line: You can commercially use these images without obtaining an additional license from OpenAI. The main limitation is that you may not have exclusive copyright protection over the AI-generated artwork itself.
