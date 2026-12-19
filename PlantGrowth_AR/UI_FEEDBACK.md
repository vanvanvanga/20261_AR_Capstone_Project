# UI FEEDBACK - PROBLEMS TO BE ADDRESSED

**Currently reviewing:** Phase 3 screens.

## [DONE] As seen in `phase3_active_collapsed.png`:

- The knob for the playback bar seems squished vertically; I want this to be a small round knob
- The notches for each day on the bar aren't clear, and the day # aren't spaced evenly with the "Day" unit marker
- The shadow on the disabled Snap button, the playback controls tile and the narration tiles are a different color from the container's border
- Why is the locked quiz also selected here?
- The "Marker detected" tile doesn't have a background yet
- I want to make the bottom tab bar taller, with screen names capitalized
- I want to increase all current font sizes by 1.5x, and for the UI to scale accordingly, but this change should be adjustable in a script so I can try out different sizes

## [DONE] In addition, in `phase3_conditions_popover.png`:

- The ends of each slider bar seems tapered. I want the slider bar to be a straight horzontal bar.
- The notches seem too oval; I want them to be rounded rectangles.
- The warning text under conditions
- The shadow of the selected Environment conditions button and the popout modal is a different color than the border
- The triangle connector box of the popup modal isn't connected to the button
- The connecting border between the connector and the modal is the dark brown (I'd want this to be the background color)
- I want to add more padding to the container box of the popup modal

## [DONE] In addition, in `phase3_parts_popover.png`:

- Similar problems as above, plus:
- The radius, border thickness and gap spacing between the discovered parts and undiscovered parts seem ununiform
- Make the notification-style indicator lie on the top right of the button, not the icon
- I want to see a preview with description text of a part expanded

## [DONE] In addition, in `phase3_hotspot_callout.png`:

- The "Cotyledons" name toast has a light hairline border around the container. I want this removed.
  - The above also has a light background; I want this dark, like the current border color, and make the text light to be readable.
- The top and bottom padding of the part explanation popup aren't consistent in width.
- Is the explanation popup dismissed when user taps outside of it? If not, then I want to implement this.

## [DONE] In addition, in `phase3_zoom_drawer.png`:

- The zoom slider bar is too short and the ends are tapered, when they should be rounded.

## [DONE] Scroll when overflow

- In the Help screen and the popup Parts modal, when text overflows (e.g. when accordion items are expanded), the overall container box isn't scrollable so the user can see all of the content. I want them to scroll then.

## [DONE] Environment conditions pop up modal Cancel behavior

- Pressing Cancel should not reset the playback bar.

## [DONE] Environment conditions pop up modal outside tap behavior

- When conditions sheet is open, tapping outside the sheet should have the same effect as pressing Cancel.

## [PENDING] Environment conditions pop up modal Done behavior

- Changing values on each of the condition slider should not affect the playback bar until Done is tapped.

## [PENDING] Narration box overflow

- The day narration box should fit content, but allow for a description with a max height of 4 lines, then allow scrolling.
