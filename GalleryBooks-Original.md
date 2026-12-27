# Gallery Books

Open Gallery Books.app on an Apple Silicon Mac. The regular walk starts in the Council Chamber. Press E to use the lift. Look for four pale gold signs on a spine. The same sequence appears horizontally on the cover and beside the open book symbol. Click the spine or the symbol, or press E to read. When the cursor is locked, look at the volume and click once. Close the book to restore the sign-only view, even after a repeat reading.

In the gallery, The Shape of Order lies open on the horseshoe table. Portraits of Civilization is open beside the cup and zebra chair at the east table. Click either open volume or press E to read.

Each of the three office computers in the domed library holds all nine books. Look at the screen and scroll or press the left and right arrow keys to browse. With the cursor free you can also click the side arrows on the glass. Click the center or press E to read. The shelf, table and computer copies share one entry per title in Notes.

Looking at a book within reach brings its spine slightly forward. The [E] mark and book symbol appear at the bottom. In the reading view the open volume on the left uses only the original gallery signs. Drag to inspect the angle and release to return it to the reading position. Click the left or right leaf to turn back or forward.

## Keyboard controls

| View | First | Second | Third | Fourth | Fifth |
| --- | --- | --- | --- | --- | --- |
| Reader | [A] Previous page | [D] Next page | [Tab] Notes | [L] Language | [Esc] Close or return |
| Notes | [W] Previous title | [S] Next title | [E] Read again | [L] Language | [Esc] Close or return |

The footer has a fixed position. Unavailable page commands appear dimmer. With no saved titles, only language and close are available in Notes.

The reader starts in Chinese. Press L or click the language command to switch between Chinese and English without turning the page. The physical book keeps its original marks in both languages.

A and D, the arrow keys and the mouse wheel turn the page. Click the text to turn the page, or use the controls below it. The second page saves the title in Notes and adds a check mark to the shelf cue. Notes include the original four signs and location. Press Tab to open Notes, choose a title with the mouse or the up and down arrows and press E or click the selected title to read it again. Esc goes back.

For the reading tour, run the following command from the folder containing the app. The tour starts at the horseshoe table. Close the book with Esc and press F7 to visit the east table and then the nine shelves. F8 moves between the gallery and the library. In the library F7 visits the three computers. On some keyboards hold Fn while pressing F7 or F8.

```sh
open -n "Gallery Books.app" --args -reading-tour
```

## Reading list

1. 论理性与文明 / On Reason and Civilization — Board of Public Education (Main gallery, opposite the notice)
2. 秩序的形状 / The Shape of Order — Institute of Urban Architecture (North arcade)
3. 慧骃文明简史 / A Brief History of the Houyhnhnms — Office of Historical Records (West gallery, by the writing desk)
4. 公共劳动与秩序 / Public Labor and Order — Office of Public Labor (Main gallery, south of inspection)
5. 耶胡行为观察 / Observations on Yahoo Behavior — Institute of Behavioral Studies (West wing, return passage)
6. 公共审议准则 / Principles of Public Deliberation — Council for Public Deliberation (Main gallery, outside the council chamber)
7. 文明的肖像 / Portraits of Civilization — Public Gallery of Art (East gallery, by the reading nook)
8. 一位观察者的笔记 / Notes of an Observer — Anonymous (Northwest, end shelf)
9. 外来访客须知 / A Guide for Foreign Visitors — Office of Foreign Affairs (Main gallery, by the beaded curtain)

## Editing

Use Unity 6000.6.6f1. Edit Assets/StreamingAssets/ReadingRoom/books.json for the text and physical shelf slots. Stable book IDs and evidence keys preserve reading progress. Each book has an English text and its original Chinese text in zh. The titleSigns and imprintSigns fields select strokes from the gallery's original 14-sign inventory. The new sequences identify individual books and have no assigned pronunciation. From the project root, run `python3 get_signs.py` to extract the paths from Assets/GalleryOpening/Writing/Source/make_houy_script.py, then `swift Bindings.swift` on macOS to typeset the nine covers, spines and transparent cues. Then run ReadingRoomEditor.Build in Unity batch mode. The four original scene names are retained as internal identifiers. BookForm.cs creates shelf volumes. OpenVolume.cs builds the bound page blocks and moving leaf, BookPortrait.cs controls their camera and turn animation, and Folio.shader renders the paper and ink. BookLayout.cs handles typography, language and mouse controls.

Bindings.swift also generates 18 reading spreads under Resources/Folios, the two matching paper spreads and the nine display textures under Resources/Exhibits. ReadingFurniture.cs builds the open books, angled stands and computer displays. The text-like marks on the paper follow the gallery's decorative script. Select a book to reveal the translated text.

The two evidence keys are labor_manual and deliberation_code. The original in-world notice still concerns Y-17. The observer's book refers to Y-07 and Y-12. This edition covers reading and notes. It does not progress the cases.


## Exhibition

Start with `-art-tour` to visit the first brass plaque. F9 cycles through the seven stops when no reader is open. E or click opens the picture, Space zooms, L changes language, Esc returns. Tab opens the shared notebook. Only works opened by the player are saved, independently of case evidence. The seven original works and three new 4 × 3 texture sheets live in Assets/Source/HorseArt. Print numbers 8–43 run from the top left of Salon-1 to the bottom right of Salon-3 in row order. The new sheets supply 36 decorative prints. Each section uses a print at most once. Start with `-art-tour -salon-view` for the view down the full arcade. Edit Assets/StreamingAssets/ReadingRoom/paintings.json for labels and Assets/Editor/HangingPlan.json for positions. ExhibitionEditor.cs generates new mesh copies from the original masters, leaving the masters intact. Rebuild via ReadingRoomEditor.Build. The build verifies doorway clearances and checks 49 sample points per print at close range and from the aisle. Run with -reading-tour -curtain-view to check the shelf next to the curtain.


## Interface typography

The player includes Huiwen-MinchoGBK for Chinese and IM Fell English for large English headings. Alegreya is set at 475 for text and 650 for key names and smaller headings. The project loads them from Assets/Typography/Resources/Press. The fictional script on the signs and open pages is unchanged. See FontNotices for credits and license details.

## Sky lift

Press Q at either landing to cycle through the three signs. They represent Golden Day, Jade Avenue and Blue Night from left to right. Blue Night is selected by default. Press E to board. The lit sign above the door shows the current ride. Use Q or the three upper controls to select the next ride. The lower sign pauses and resumes motion. Space pauses and resumes movement. The gallery and council doors share the same cabin and the library remains behind the beaded curtain.

Tap E to use a control or a chair. To skip, hold E for 0.8 seconds over empty space. Release early or aim at an object to cancel.

## Visit Request Receipt

Start with -return-slip for a short walk to the desk. Stand on the mat and look up at the form. Press E to compare the original to its translation, L to change language and Esc to return. This optional document keeps case Y–17 and does not affect notebook progression.

## Gallery palettes

In the gallery, step away from the elevator, close any open document and press 1, 2 or 3 for 信任感, 知识渊博 or 迷蒙感. The lift uses these keys independently. Launch with -return-slip -gallery-look 2 to start at the desk in the second palette.
