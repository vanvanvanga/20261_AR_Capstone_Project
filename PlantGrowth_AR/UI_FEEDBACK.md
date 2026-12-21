# UI FEEDBACK - PROBLEMS TO BE ADDRESSED

**Currently reviewing:** Phase 5 screens.

## [DONE] `phase5_progress_0pct.png`

- I want to remove the Celebrate button from the user's view. In real use, Celebration modal should appear only after all milestones are achieved. There could be a shortcut button (e.g. F9) to test all milestones achieved mode in Play mode.

- The progress bars should be round on the 2 ends / border-radius 50%

- Reset All Progress button's width should be fit to the content, not span the entire screen

## [DONE] `phase5_quiz_confirm.png`

- The Ready For The Quiz container's height should be fit to the content, not span the entire screen
  - The lip button and the border color should be the same
- The Start Quiz and Not Now buttons should be fit to the content, not span the entire screen. They should also be the same height (= current Start Quiz button's height).

## [DONE] `phase5_quiz_feedback_correct.png`

- The lip button and the border color of answer tiles should be the same
- In Play mode, elements are not positioned correctly as the verification capture image. Why is this?
- The feedback box has text overlapping. This box's size should be adaptive to its content.
- The feedback's top border should be rounded and have no dark border color instead

## [DONE] `phase5_quiz_out_of_lives.png`

- The Out Of Lives container's height should be fit to the content, not span the entire screen
- The lip button and the border color of answer tiles should be the same

## [DONE] `phase5_quiz_summary.png`

- The containers' height should be fit to the content, not span the entire screen
- Make the stars' corners more rounded, and remove the dark outline, leaving only fill, shadow and highlight
- The lip button and the border color of answer tiles should be the same

## [DONE] `phase5_quiz_review.png`

- The Last Attempt and Best Score containers' height should be fit to the content, not span the entire screen

## [PENDING] Add confirmation before exit quiz

- Add a confirmation popup when the user clicks on Back on Active Quiz screen, like in the interactive preview.

- Add a congratulatory popup when user gets all answers right, but only after the screen animation's finished playing, like in the interactive preview. Also, add a shortcut for dev to immediately get all answers right and see effect.

## LOW PRIORITY - LEAVE FOR LAST

### [PENDING] PHASE 3 - Narration box overflow

- The day narration box should fit content, but allow for a description with a max height of 4 lines, then allow scrolling.
