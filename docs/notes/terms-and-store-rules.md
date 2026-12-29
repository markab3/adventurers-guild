# Terms and store rules: what the pages say

A research note. Not authoritative (see the authority hierarchy in `AGENTS.md`), **not legal advice**, and it concludes nothing about what the owner may or may not do. It records what the text of each page says, so the owner or a lawyer can decide. Related: [open-questions.md](open-questions.md) item 1e, [portrait SOURCE.md](../../game/assets/portraits/SOURCE.md).

## How to read this note

- **Retrieved** for every page: 2026-12-29 (the date the text was fetched, with `curl` for static pages and a browser for one script-rendered page). Everything in this note is the text as it stood on that day; these pages change.
- Each claim has: the URL, the page title, the date shown on the page (or "no date shown"), a **verbatim quote** (the operative sentence, under 40 words) and then a **Summary** line that is the note author's paraphrase, marked as such. If the quote and the summary ever disagree, the quote wins.
- **UNVERIFIED** means the text could not be fetched, was ambiguous, or does not say the thing. Nothing here is filled in from memory.
- The country version on the Google Terms page was "United States" (stated on the page). Other regions may differ. Not checked.
- Pages were read as plain text extracted from the HTML. Tables, links and tooltips may have been lost; links inside a page (for example "Content Policy") were not all followed.

## 0. Sources fetched and not fetched

| # | Page | Fetched? |
|---|---|---|
| 1 | OpenAI Terms of Use | Yes |
| 2 | OpenAI Usage policies | Yes |
| 3 | OpenAI Sharing & publication policy | Yes |
| 4 | OpenAI Services Agreement (business terms, covers the API) | Yes |
| 5 | Google Terms of Service | Yes |
| 6 | Google Generative AI Additional Terms of Service | Yes |
| 7 | Google Generative AI Prohibited Use Policy | Yes (the announced Jan 5, 2027 update was **not** read) |
| 8 | Gemini Apps Privacy Hub (terms that apply) | Yes |
| 9 | Gemini Apps Help: Verify AI-generated images (SynthID) | Yes |
| 10 | Gemini API Additional Terms of Service | Yes, but only through a browser (static fetch returned an empty shell) |
| 11 | Google Play: AI-Generated Content policy, plus its explainer | Yes |
| 12 | Google Play: User Generated Content, Deceptive Behavior, Metadata | Yes |
| 13 | Google Play: content rating, Data safety, target API level, testing for personal accounts, Get started (fee), App Bundle | Yes |
| 14 | Apple App Review Guidelines | Yes |
| 15 | Apple Developer Program membership details, enrol page, Upcoming Requirements, Xcode system requirements | Yes |
| - | Google Play "Developer Program Policy" top-level page | **No.** The URL tried returned a generic Google Help page. The individual policy pages above were read instead. UNVERIFIED whether the top-level page adds anything. |
| - | Google Play "Android developer verification" (named in the Play Console Help menu) | **Not fetched, not read.** UNVERIFIED what it requires. |
| - | OpenAI "Content Policy" (linked from the Sharing policy) | **Not fetched.** The Usage policies page above was read instead. |
| - | Google "Generative AI in Google Workspace Privacy Hub" and any Google AI Pro/Ultra plan terms | **Not fetched.** UNVERIFIED. |
| - | Any Steam, Itch, or other storefront; any national copyright law | Out of scope, not fetched. |

## 1a. OpenAI: ownership, commercial use, restrictions, disclosure

### Which document applies to what

**Source:** https://openai.com/policies/terms-of-use/ , title "Terms of Use | OpenAI", date shown: "Published: January 1, 2026" and "Effective: January 1, 2026". Retrieved 2026-12-29.

> These Terms of Use apply to your use of ChatGPT, DALL·E, and OpenAI’s other services for individuals

> govern use of ChatGPT Enterprise, our APIs, and our other services for businesses and developers.

Summary (author's): the consumer ChatGPT terms are this page. The API and business use sit under a separate agreement (see "Services Agreement" below). **UNVERIFIED:** which account type (free, Plus, Pro, Team) and which tool inside ChatGPT produced sets 4 and 6. The owner has not said. The Terms of Use page names "ChatGPT" and "DALL·E" but does not name a specific current image model.

### Ownership of output

**Source:** same page (Terms of Use, Effective January 1, 2026), section "Content".

> you (a) retain your ownership rights in Input and (b) own the Output. We hereby assign to you all our right, title, and interest, if any, in and to Output.

Summary (author's): the text assigns whatever rights OpenAI has in the output to the user, "to the extent permitted by applicable law". It says nothing about whether the output is protected by copyright; that depends on law the page does not describe.

### Similarity and exclusivity

> Due to the nature of our Services and artificial intelligence generally, output may not be unique and other users may receive similar output from our Services.

Summary (author's): the text does not promise unique output.

### Commercial use

**UNVERIFIED (not stated).** The word "commercial" does not appear in the Terms of Use text as fetched. The text assigns output to the user (above) but contains no sentence that says "you may use output commercially" or forbids it. The ChatGPT answer pasted by the owner (SOURCE.md) says commercial use is permitted; that answer is not a page of the Terms and is not checked by this note beyond the absence of the word.

### Restrictions that touch generated images

**Source:** same page, section "What you cannot do".

> Represent that Output was human-generated when it was not.

> Use Output to develop models that compete with OpenAI.

> Modify, copy, lease, sell or distribute any of our Services.

Summary (author's): there is a listed prohibition on representing output as human generated. Whether a game's credits, store listing or portrait files do or do not "represent" anything is a question for the owner or a lawyer. The same page requires users to follow the "Sharing & Publication Policy" and "Usage Policies".

**Source:** https://openai.com/policies/usage-policies/ , title "Usage policies | OpenAI", date shown: "Effective: December 17, 2026". Retrieved 2026-12-29.

> use of someone’s likeness, including their photorealistic image or voice, without their consent in ways that could confuse authenticity

> deceit, fraud, scams, spam, or impersonation

Summary (author's): the usage policies list prohibited purposes. Of the ones read, the two quoted are the closest to character art. Nothing on the page mentions game art, store disclosure or attribution.

### Disclosure and attribution

**Source:** https://openai.com/policies/sharing-publication-policy/ , title "Sharing & publication policy | OpenAI", date shown: "Updated: November 14, 2022". Retrieved 2026-12-29.

> Attribute the content to your name or your company.
> Indicate that the content is AI-generated in a way no user could reasonably miss or misunderstand.

Summary (author's): this is a list of conditions for posting AI content to social media, livestreaming and demonstrations. It is dated 2022 and the page's other section is about text "co-authored with the OpenAI API" (it mentions GPT-3). **UNVERIFIED / ambiguous:** whether it applies to images made in ChatGPT today, or to images shipped inside a game. The Terms of Use say users must follow this policy. This is a question for a lawyer.

The ChatGPT answer pasted by the owner says no attribution is required. The Sharing & publication policy text above says "Attribute" and "Indicate ... AI-generated" for the cases it covers. These two are not reconciled here.

### Services Agreement (API / business)

**Source:** https://openai.com/policies/services-agreement/ , title "OpenAI Services Agreement | OpenAI" (linked as the Business Terms), date shown: "Effective: January 1, 2026". Retrieved 2026-12-29.

> As between Customer and OpenAI, to the extent permitted by applicable law, Customer: (a) retains all ownership rights in Input; and (b) owns all Output.

Summary (author's): the API/business agreement has the same ownership shape as the consumer terms. Which one applies depends on how the images were made (ChatGPT app: Terms of Use; API: this agreement). UNVERIFIED which one applies to sets 4 and 6.

## 1b. Google Gemini: which terms apply, ownership, restrictions, SynthID

### Which terms apply to the Gemini app

**Source:** https://support.google.com/gemini/answer/13594961 , title "Gemini Apps Privacy Hub - Gemini Apps Help", dates shown: "Last updated: December 14, 2026" (page) and "Last updated: November 16, 2026" (Gemini Apps Privacy Notice section). Retrieved 2026-12-29.

> The Google Terms of Service and the Generative AI Prohibited Use Policy apply to Gemini Apps.

Summary (author's): for consumer Gemini app images the page names two documents: the Google Terms of Service and the Generative AI Prohibited Use Policy. The same page says a work or school account "may be subject to different data handling terms" (Workspace). **UNVERIFIED:** whether a paid Google AI plan adds terms; not fetched.

### The Generative AI Additional Terms of Service no longer apply (with an exception)

**Source:** https://policies.google.com/terms/generative-ai , title "Generative AI Additional Terms of Service", date shown: "Last Modified: August 9, 2023". Retrieved 2026-12-29.

> We updated the Google Terms of Service on May 22, 2024 to cover AI-related topics. As of that date, these Generative AI Additional Terms of Service no longer apply, unless you’re a business partner with a signed agreement

Summary (author's): this page states it is superseded for ordinary users. It is not the applicable terms for the Gemini app. Its text on "Use restrictions" ("You may not use the Services to develop machine learning models") is therefore not relied on here.

### Ownership of generated content

**Source:** https://policies.google.com/terms , title "Google Terms of Service – Privacy & Terms – Google", date shown: "Effective July 30, 2026", country version United States. Retrieved 2026-12-29. Section "Content in Google services".

> Some of our services allow you to generate original content. Google won’t claim ownership over that content.

Summary (author's): Google says it does not claim ownership. The sentence does not say that the user owns it, does not say it is copyrightable, and does not grant a licence. **Commercial use: UNVERIFIED (not stated).** The word "commercial" appears once in the page, in a definition of "consumer" (personal, non-commercial purposes), not as a rule about generated content.

### Restrictions in the Terms of Service

Same page, section "Don’t abuse our services".

> misleading others into thinking that generative AI content was created by a human

> using AI-generated content from our services to develop machine learning models or related AI technology

Summary (author's): two listed items. Whether publishing portraits in a game counts as "misleading others" is a question for a lawyer.

### Prohibited Use Policy

**Source:** https://policies.google.com/terms/generative-ai/use-policy , title "Generative AI Prohibited Use Policy", date shown: "Last Modified: December 17, 2024". The page also says: "We are updating the Generative AI Prohibited Use Policy on January 5, 2027." The updated text was **not read** (UNVERIFIED). Retrieved 2026-12-29.

> Misrepresenting the provenance of generated content by claiming it was created solely by a human, in order to deceive.

> Impersonating an individual (living or dead) without explicit disclosure, in order to deceive.

Summary (author's): the listed prohibitions are conditioned on deceiving. The page lists no attribution or disclosure requirement for publishing generated images.

### SynthID and Content Credentials

**Source:** https://support.google.com/gemini/answer/16722517 , title "Verify AI-generated images, videos, and audio - Computer - Gemini Apps Help", no date shown. Retrieved 2026-12-29.

> SynthID: Uses invisible watermarks to determine if images, videos, and audio were generated or edited specifically by Google's AI models.

> The digital watermark will usually still exist even if the image, video, or audio is re-scaled, re-colored, compressed or altered in other ways.

Summary (author's): Gemini images carry an invisible watermark that a Gemini verification tool can check for; the page says the watermark usually survives rescaling and recolouring, but "there's still a chance" it will not after many alterations. The page describes a verification tool, **not a rule that the user must disclose or keep the watermark**. It also mentions "Content Credentials" metadata. UNVERIFIED: whether the portrait PNGs in this repository still carry the watermark or metadata (not tested; the sheets were sliced and copied by tooling).

### Gemini API (not the Gemini app)

**Source:** https://ai.google.dev/gemini-api/terms (redirects to https://aistudio.google.com/docs/terms), title "Gemini API Additional Terms of Service - Gemini API | Google AI Studio", date shown: "Effective March 23, 2026". Read through a browser. Retrieved 2026-12-29.

> Some of our Services allow you to generate original content. Google won't claim ownership over that content. You acknowledge that Google may generate the same or similar content for others

> you'll comply with applicable law in using generated content, which may require the provision of attribution to your users when returned as part of an API call.

Summary (author's): the API terms have the same "won't claim ownership" sentence plus a statement about attribution when content is returned through an API. The consumer Gemini app page names the Google Terms of Service and Prohibited Use Policy, not these API terms. UNVERIFIED which route made sets 1, 2, 3, 5: the owner said "Gemini" only.

## 2a. Google Play

All pages: Play Console Help, retrieved 2026-12-29. Most Play Console Help pages show **no last-updated date**; this is said per item.

### AI-Generated Content policy

**Source:** https://support.google.com/googleplay/android-developer/answer/13985936 , title "AI-Generated Content - Play Console Help", no date shown.

> apps that generate content using AI must comply with existing Google Play Developer Policies

> Apps that generate content using AI must contain in-app user reporting or flagging features that allow users to report or flag offensive content to developers without needing to exit the app.

**Source:** https://support.google.com/googleplay/android-developer/answer/14094294 , title "Understanding Google Play's AI-Generated Content policy - Play Console Help", no date shown.

> Text-to-image, voice-to-image, and image-to-image apps that use AI to generate images.

> Apps that merely host AI-generated content and are unable to create content using AI, such as social media apps that do not contain AI content generation features.

Summary (author's): the policy is written about **apps that generate content with AI** (chatbots, image generators). The second quote is from the list of apps the explainer says are not covered. The text read has no sentence about an app that ships fixed AI-made art. It also has no store-listing label or disclosure field for AI art. UNVERIFIED whether Play Console asks about AI content in another form (for example in the App content declarations); not checked. Whether Underhanded Empire is a "generative AI app" under this text is a question for the owner (the game, as far as the repo shows, does not call an image generator at run time; this is an inference from the repo, not from these pages).

### Deceptive behaviour and metadata

**Source:** https://support.google.com/googleplay/android-developer/answer/17006354 (fetched through answer/9888077), title "Deceptive Behavior - Play Console Help", no date shown.

> Apps must provide an accurate disclosure, description and images/video of their functionality in all parts of the metadata.

**Source:** https://support.google.com/googleplay/android-developer/answer/9898842 , title "Metadata - Play Console Help", no date shown.

> You must ensure your app's metadata accurately reflects its functionality and is appropriate for all users.

Summary (author's): store listing text, screenshots and icon must match the app. The text read does not mention AI art specifically.

### User generated content

**Source:** https://support.google.com/googleplay/android-developer/answer/9876937 , title "User Generated Content - Play Console Help", no date shown.

> User-generated content (UGC) is content that users contribute to an app, and which is visible to or accessible by at least a subset of the app's users.

Summary (author's): the UGC rules (in-app reporting, blocking, moderation) apply to apps with such content. The repo has no user-contributed content today (inference from the feature docs; no multiplayer or sharing is decided, see open-questions.md items 2 to 4).

### Content rating

**Source:** https://support.google.com/googleplay/android-developer/answer/9859655 , title "Content rating requirements for apps, games, and the ads served on both - Play Console Help", no date shown.

> To receive a rating for each of your apps and games, fill out a rating questionnaire in Google Play Console.

Summary (author's): a questionnaire is required for new apps, existing unrated apps and updates that change content or features. Misrepresenting content "may result in its removal or suspension" (the page's words).

### Data safety form

**Source:** https://support.google.com/googleplay/android-developer/answer/10787469 , title "Provide information for Google Play's Data safety section - Play Console Help", no date shown (a change log on the page runs to 2022).

> All developers must declare how they collect and handle user data for the apps they publish on Google Play

> Even developers with apps that do not collect any user data must complete this form and provide a link to their privacy policy.

Summary (author's): the form and a privacy policy link are required even if no data is collected.

### Target API level for new apps

**Source:** https://support.google.com/googleplay/android-developer/answer/11926878 , title "Target API level requirements for Google Play apps - Play Console Help", the page text says "Starting August 31, 2026".

> New apps and app updates must target Android 16 (API level 36) or higher to be submitted to Google Play

Summary (author's): the page says an extension to November 1, 2026 could be requested (that date is already past on the retrieval date). The Wear OS, Automotive, TV and XR exceptions are on the page. The Godot setup in [tooling-gaps.md](tooling-gaps.md) lists Android platform 34 for Godot 4.3. **That is a gap against this text: confirm** (see section 4).

### App Bundle

**Source:** https://developer.android.com/guide/app-bundle , title "About Android App Bundles | Other Play guides | Android Developers", page footer "Last updated 2026-11-16 UTC".

> From August 2021, new apps are required to publish with the Android App Bundle on Google Play.

### Testing before production (personal accounts)

**Source:** https://support.google.com/googleplay/android-developer/answer/14151465 , title "App testing requirements for new personal developer accounts - Play Console Help", no date shown.

> Developers with personal accounts created after November 13, 2023, must run a closed test for their app with a minimum of 12 testers who have been opted in continuously for at least 14 days.

Summary (author's): numbers on the page: 12 testers, 14 days continuous, closed test, then apply for production access. The "Get started" page also says personal account owners "must verify access to an Android device using the Play Console mobile app before publishing apps" (see the Get started quote below). UNVERIFIED whether a given owner account counts as "personal"; not known.

### Developer registration fee

**Source:** https://support.google.com/googleplay/android-developer/answer/6112435 , title "Get started with Play Console - Play Console Help", no date shown.

> There is a US$25 one-time registration fee.

> personal account owners must verify access to an Android device using the Play Console mobile app before publishing apps.

The page also says Google "may require a valid government ID and a credit card, both issued under your legal name".

## 2b. Apple App Store

All pages retrieved 2026-12-29.

### AI-generated content in the App Review Guidelines

**Source:** https://developer.apple.com/app-store/review/guidelines/ , title "App Review Guidelines - Apple Developer", date shown: "Last Updated: October 16, 2026".

> Apps that enable users to create, generate, upload, share, or otherwise contribute content present particular challenges, including intellectual property infringement, nonconsensual intimate imagery, and anonymous bullying. This includes social media, user-generated content platforms, and AI content creation apps.

> You must clearly disclose where personal data will be shared with third parties, including with third-party AI, and obtain explicit permission before doing so.

Summary (author's): guideline 1.2 (User-Generated Content) names "AI content creation apps" and lists required features (filtering, reporting, blocking, published contact information). Guideline 5.1.2(i) names third-party AI in a personal-data disclosure rule. The words "AI" or "artificial intelligence" appear in those two places only in the page text read. **The page text has no sentence about AI-generated art assets shipped inside an app** (checked by searching the extracted text for "AI", "artificial intelligence", "machine learning", "generative", "artwork"). That is the absence of text on this page, not a statement that Apple has no rule elsewhere.

### Other guidelines that touch art and listings

> Don’t use protected third-party material such as trademarks, copyrighted works, or patented ideas in your app without permission

Guideline 5.2.1 (Intellectual Property). Summary (author's): it is about third-party material. Whether AI output can contain such material is not addressed in the text read.

> Answer the age rating questions in App Store Connect honestly so that your app aligns properly with parental controls.

Guideline 2.3.6. Also 2.3 (accurate metadata) and 5.1.1(i): a privacy policy link is required in App Store Connect and in the app; 5.1.1(v): apps that support account creation must offer account deletion within the app. Guidelines 4.x read (4.1 Copycats, 4.2 Minimum Functionality, 4.3 Spam) do not mention AI. Summary (author's): these are general and none names art provenance.

### Developer Program fee

**Source:** https://developer.apple.com/programs/whats-included/ , title "Membership Details - Apple Developer Program - Apple Developer", no date shown (footer "Copyright © 2026 Apple Inc.").

> The Apple Developer Program is 99 USD per membership year, or in local currency where available.

### Build requirements for submission

**Source:** https://developer.apple.com/support/upcoming-requirements/ (requested as /news/upcoming-requirements/), title "Upcoming Requirements - Support - Apple Developer", dated entries "Since April 28, 2026" and "Since September 9, 2026".

> Apps uploaded to App Store Connect must be built with Xcode 26 or later using an SDK for iOS 26, iPadOS 26, tvOS 26, visionOS 26, or watchOS 26.

> iOS and iPadOS apps uploaded to App Store Connect must target iOS 13 or later.

**Source:** https://developer.apple.com/xcode/system-requirements/ , title "SDK and system requirements - Xcode - Apple Developer", no date shown.

> Xcode 27.3 macOS Tahoe 26.6 or later

Summary (author's; the quote is table cells joined from the flattened text, not a sentence): the latest Xcode listed (27.3) lists "macOS Tahoe 26.6 or later" as supported macOS; Xcode 26.6 listed "macOS Tahoe 26.2 - macOS Tahoe 26.x"; Xcode 26.0.1 listed "macOS Sequoia 15.6 - macOS Tahoe 26.x". Table layout was lost in extraction, so the pairings are as read in the flattened text. A Mac is needed for any of this; the dev host is Linux (see ADR-001 and open-questions.md item 7). Nothing here was executed.

## 3. Questions for the owner or a lawyer (not answered here)

1. Which exact products made each set: ChatGPT (which account type and tool; image model?) and Gemini (app, which plan, or API)? Which terms version applied on the day each image was made? (The pages above are the 2026-12-29 versions; earlier ones are under "Previous version" / "Archived versions" links, not fetched.)
2. OpenAI: does the Sharing & publication policy (2022, written about text and social posts) apply to images shipped in a game? Does the Terms of Use ban on representing output as human-generated affect how credits or the store listing are worded?
3. OpenAI and Google: the ownership sentences say "to the extent permitted by applicable law" (OpenAI) and "won’t claim ownership" (Google). What does the user hold in practice, in which countries? Is the owner's own editing enough to change the answer?
4. Google: no sentence about commercial use of Gemini app images was found in the Terms of Service text read. Is that enough, or is a statement from Google needed? Do paid plans or Workspace add terms?
5. Gemini: does the SynthID or Content Credentials information need to be kept, and does either require disclosure? Do the portrait PNGs still carry them?
6. Are the portraits in a **public** repository a separate question from shipping them in an app (licence offered to others, redistribution)? What licence, if any, should the repository state?
7. Google Play: does the AI-Generated Content policy apply to a game that only ships pre-made AI art? Is there any AI-content question in Play Console today?
8. Apple: Apple's guidelines text read does not address AI art assets. Is there anything in App Store Connect (the privacy or age-rating questionnaires) that asks? Needs checking by someone with a developer account.
9. Does the owner want to label AI art in credits, the store listing or the in-game About screen, regardless of what the pages require?
10. Which jurisdiction's copyright law applies to a mobile game sold in several countries?
11. What are the owner's account types (personal or organisation, on Google Play) and where does the owner live? These change the testing and identity-verification rules above.
12. Has the owner decided whether to replace the AI portraits with commissioned art before any store release?

## 4. What this means in practical terms (facts from the quoted text only)

- The quoted OpenAI text assigns output to the user "to the extent permitted by applicable law" and says output "may not be unique". It has no commercial-use sentence. The portraits for sets 4 and 6 are in a public repository. **Confirm** with a lawyer what that gives the owner.
- The quoted Google text says Google "won’t claim ownership". It has no commercial-use sentence in the Terms of Service text read. Sets 1, 2, 3 and 5 are Gemini. **Confirm.**
- Both OpenAI and Google list a ban on misleading others about human authorship. Any credits or store text that describe the portraits should be accurate. A disclosure line in the credits or listing is a candidate; the owner decides.
- The OpenAI Sharing & publication policy text says to "Attribute" and "Indicate that the content is AI-generated" for the cases it covers. Whether that covers a game: **confirm**.
- Google Play's AI-Generated Content policy is written for apps that generate AI content. If the app only ships fixed art, the text read does not clearly cover it. **Confirm.** If a future version lets players generate AI content, the policy requires in-app reporting.
- Google Play requires, before release: a content rating questionnaire, the Data safety form (even with no data collected) with a privacy policy link, a target of Android 16 (API level 36) or higher for new apps, an Android App Bundle, and (for personal accounts created after November 13, 2023) a closed test of 12 testers for 14 days continuously, plus a US$25 one-time fee. The Godot 4.3 setup in `tooling-gaps.md` lists Android platform 34; **that is below the quoted target level: confirm and plan**, as an engineering question for a later card.
- Apple requires: a US$99 per membership year Developer Program membership, uploads built with Xcode 26 or later, iOS 13 or later as the target, a privacy policy link, age-rating answers, and account deletion if accounts are created. All of that needs a Mac; none of it was run on this host.
- Apple's guidelines text read does not mention AI-generated art assets. That is only the text on that page.
- The Gemini Prohibited Use Policy is due to be updated on January 5, 2027; the updated text should be re-read after that date.
