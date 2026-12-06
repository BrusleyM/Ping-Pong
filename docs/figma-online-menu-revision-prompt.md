# Figma Make revision prompt: online and same-Wi-Fi multiplayer menus

Paste this into the existing Figma Make project ("Review VR Ping Pong Brief"). It adds screens and changes the Choose where screen; it keeps every other screen, token, font and component exactly as they are.

---

Revise this project: ADD the multiplayer screens below and UPDATE the "Choose where" screen. Keep the party look (bold rounded panels, chunky shadows, confetti dots), the tokens (primary #FF3F88, secondary #18BDEB, accent #FFD43B, success #49DDA7, danger #F24F5E, surface #2D195E, surface raised #47267C, ink #23113F) and the fonts (Fredoka Bold titles, Nunito ExtraBold body).

## Where these are seen
VR headset (Meta Quest), a world-space panel about 0.55 m from the player's face, pointed at with a ray or poked with a finger. Buttons at least 72 px tall at the 1200 x 800 frame, labels never below 40 px. There is no keyboard: the player never types.

## Update: Choose where
Three cards instead of two: Solo (existing), Same Wi-Fi (new: "Play a friend in the same room, no internet needed", Wi-Fi icon), Online (existing card, remove the SOON tag and lock, "Play a friend anywhere"). The step counter becomes "STEP 1 OF 3" for Solo and the multiplayer path skips Choose who and Choose difficulty.

## New screens (each as a frame, 1200 x 800)
1. Same Wi-Fi: two big buttons, Host a game and Join a game, plus Back. One line under the title: "Both headsets must be on the same Wi-Fi."
2. Hosting: title "Waiting for a player". Show the host's address as one huge line (example 192.168.1.57) with the caption "Your friend picks this address". Animated paddle-and-ball waiting loader. A Cancel button.
3. Join: title "Join a game". The address is shown as four number blocks (192 . 168 . 1 . 57) where only the last block is editable, with big minus and plus buttons (and a +10 button) under it, because nobody can type in VR. A Join button (success green) and Back. Variant: no Wi-Fi found (Join disabled, text "Connect to Wi-Fi first").
4. Connecting: the existing loading style, text "Connecting to 192.168.1.57".
5. Could not connect: danger colour, text "Could not connect", reason line ("check the address and Wi-Fi", "the game is full"), buttons Try again and Back.
6. Connection lost: shown over the match, text "Your friend left", buttons Back to menu and Play solo.
7. Online lobby (for internet play, later): a six-letter join code shown huge for the host, and a code entry made of big letter-and-number buttons for the guest. Design it now so the layout is ready; mark the frame "coming next".
8. Pause menu while online: the existing pause screen with Restart removed and a danger-coloured Leave online button.

## Deliverables
- Frames for every screen and variant above, laid out with auto layout so the address and text can change length.
- Components: address block, number step button, mode card with Wi-Fi icon, waiting loader.
- A sprite export list with names in the same style as before (ui_icon_wifi, ui_address_block, ui_step_minus, ui_step_plus, ui_card_wifi), 9-slice friendly, and the text styles (font, size, weight, colour) listed next to each element.
- Show each frame over a dark background and a bright one.

Do not add: chat, friends lists, voice controls, rankings, or a settings change.
