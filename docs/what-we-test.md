# What we test

A plain-English list of what the automated tests check, written for product managers and anyone else who wants to know what the app is protected against. You don't need to read code to use it.

**Keep this page current.** Every pull request that adds, changes or removes a test updates this page in the same pull request.

_Last updated: 2026-12-09, after adding the test alert command._

## How the tests run

- **Every pull request runs all the tests automatically** in GitHub, plus a check that the real Docker image starts and works. The whole run must finish in under 5 minutes; today it takes well under a minute.
- There are three kinds of test:
  - **Logic tests** check rules on their own, such as how a plan is built or how pounds turn into kilograms. They are fast and precise.
  - **App tests** run the real app with a real (temporary) database and call it the way the web page does.
  - **Browser tests** open the app in a real Chrome-based browser, with no window, and click through it like a person would.

## The main user journey: a user's first two weeks

This is the most important test. It follows one user through their first two weeks and is the checklist for the first version people can try (the MVP). It runs twice: once for a user who uses **pounds** and once for a user who uses **kilograms**.

The user trains Monday, Wednesday and Friday with dumbbells, aiming to build muscle.

| Step | What happens | Tested yet? |
|---|---|---|
| 1 | A new user signs up and picks pounds or kilograms | ✅ Yes |
| 2 | On Monday they create their plan, and it starts that day | ✅ Yes |
| 3 | Today's workout is a full-body day: 5 exercises, 4 sets of 8–12, no weights yet | ✅ Yes |
| 4 | They enter a starting weight and log every set with one click (exercises that lift only their body take no weight) | ✅ Yes |
| 5 | The day shows all 20 of 20 sets done | ✅ Yes |
| 6 | Tuesday is a rest day | ✅ Yes |
| 7 | Wednesday and Friday go the same way, except one exercise falls short on reps | ✅ Yes |
| 8 | They log out | ✅ Yes |
| 9 | On Monday of week 2 they log back in, and their settings, plan and every set from week 1 are still there, unchanged | ✅ Yes |
| 10 | The app suggests heavier weights where they hit every rep (20 → 22.5 or 25 lb; in kilograms, round numbers like 11 or 12.5 kg; bodyweight exercises suggest 1 or 2 more reps). They take the bigger step on one exercise, keep the same weight on another, and type their own weight on a third. The exercise where they fell short gets no suggestion and keeps its weight | ✅ Yes |
| 11 | They log Monday at the new weights | ✅ Yes |
| 12 | They switch between pounds and kilograms and back, and nothing changes or drifts, including their logged weights | ✅ Yes |
| 13 | They log Wednesday | ✅ Yes |
| 14 | After Wednesday's workout they switch to a strength plan. It starts the next day, and everything they already did stays the same, including Monday of week 2 | ✅ Yes |
| 15 | On a morning when they haven't trained yet, a new plan starts that same day | ✅ Yes |
| 16 | A second user who signed up at the same time can't see or change any of the first user's things: settings, plans and logged sets (they can't read, edit, delete or reuse them, or log onto the first user's plan) | ✅ Yes |

**In the browser**, a shorter version runs:

- Sign up, open **Settings** from the tab bar at the bottom (it shows who is signed in), switch to kilograms and kilometers, reload the page, log out, log back in, and the choice is still there.
- Sign up, open **Plan** from the tab bar, pick building muscle, Monday/Wednesday/Friday and dumbbells, and create the plan. It starts today with 4 sets of 8–12, and it's still there after a reload.
- Sign up and the home page says there's no plan yet, with a link to create one. Create a muscle plan that trains today, open **Today** from the tab bar, and it shows today's "Full body" workout: 5 exercise cards at 4 sets of 8–12, about 45 minutes, and "0 of 20 sets done · 0 of 5 exercises". Bodyweight exercises (like push-ups) show only sets and reps; exercises that lift a weight say "no weight yet".
- On an exercise with no weight yet, tapping its card opens it. It says "First time. Pick a weight you could lift 12 times with good form.", and the log button stays off until there is a weight. Type 20 lb and log a set with one click: it shows as "12 × 20 lb", the card moves on to "Set 2 of 4", and the page says "1 of 20 sets done". It's still logged after a reload (and stays the exercise you're on), and after logging out (from Settings) and back in. Switching to kilograms shows it as "12 × 9.1 kg", and switching back shows exactly "12 × 20 lb" again. Tapping the set to edit it to 10 reps shows the change, and tapping it again to delete it brings the count back to 0.

- On a later day, an exercise done two days earlier at 4 sets of 12 at 20 lb (every rep) shows "Ready to go up?" with 22.5 lb, 25 lb, "Stay at 20 lb" and "Other…". Other… starts at 20 and refuses 0. Picking 25 lb makes it today's weight: the next set logs at 25 lb with one click, and the suggestion doesn't come back, even after a reload.
- **Finishing an exercise and the workout:** the first exercise is the one you're on. Log its 4 sets; the last button says "Log set 4 · finishes this exercise". The card then shrinks to one line with a check, "4 × 12 … · done", its log button is gone, and the next exercise becomes the one you're on. "+ Extra set" brings a log button back for a 5th set. With every other set in place, logging the very last set of the day opens **"Workout complete"**: "Great job. All 20 sets of Full body, done." with 20 sets and a "1-day streak". "Back to today" shows all 5 exercises done ("20 of 20 sets done · 5 of 5 exercises"). Opening Today again shows the finish screen again, and its "Preview" button opens the next training day.
- **Previewing a coming-up day from the week strip:** the strip shows Monday to Sunday with today marked. Only the coming-up training days this week can be tapped. Tapping tomorrow shows its workout, read-only (5 exercises at 4 sets of 8–12, no log buttons), and "Back to today" returns. On a Sunday the browser's clock moves to Saturday or Monday for this test, so tomorrow is in the same week.
- **Looking back at an earlier day from the week strip:** with 4 sets logged yesterday, tapping yesterday shows them, read-only, marked "Partly done", with no log buttons; "Back to today" returns. On a Monday the browser's clock moves to Tuesday for this test, so yesterday is in the same week.
- **The streak and History:** a new account's History says there are no workouts yet. With 4 sets logged today, Today shows a "1-day streak"; tapping it opens History, which lists the workout and, under Exercises, the best weight and total lifted.
- **Muscle map:** a training day shows the map marked "Planned". Choosing a main-focus muscle with the keyboard names it and highlights the exercises that work it, and "Clear" undoes that.
- **Tapping an exercise card:** on Today, tapping a card away from its name highlights it and outlines its muscles on the map; tapping again clears it. Opening a coming-up card highlights it, as before. Picking a weight, tapping the reps box or logging a set on the open card doesn't change what is highlighted. The name still works from the keyboard. The same tap works when previewing a coming-up day and when looking back at an earlier one.
- **Reset link:** open one in a signed-out browser, choose a new password and log in with it.
- **Offline:** with the server cut off, log a set; it shows as waiting to sync and is still there after a reload. Reconnect and it syncs.
- **Cardio:** add a 30-minute run on Today, see the streak start, change it to 35 minutes, find it in History, then delete it and see the streak go away.

## Accounts and signing in

- Signing up signs you in straight away.
- **Invite codes:** while sign-ups are closed, the admin can create a code for a friend on the admin page. It lets one person sign up, once, within 7 days; spaces, dashes and small letters don't matter. A wrong, used, expired or deleted code creates nothing, and a refused email or password leaves the code unused. The admin sees each code as unused, used or expired and can delete one nobody has used. A code is shown only when it is created, and only a scrambled copy is stored. Sign-up attempts are limited per visitor, so codes can't be guessed.
- Sign-ups can be closed with a setting, as they are on the staging site. Then nobody can create an account (and none is created by trying), the sign-up page says sign-ups are closed, and people who already have an account can still log in. Sign-ups are open unless the setting closes them.
- Logging in works with the right password. A wrong password and an unknown email get exactly the same answer, so nobody can find out who has an account.
- After 5 wrong passwords in a row, the account is locked for a while (15 minutes).
- The same email can't be used for two accounts.
- Passwords must be at least 10 characters. No mix of numbers or symbols is required.
- Passwords are stored only in a scrambled (hashed) form, and never appear in the app's logs.
- Logging out really signs you out.
- **Changing your password** (in Settings): you need your current one. Afterwards only the new one works, and you stay signed in on that device. A wrong current password or a too-short new one changes nothing, and 5 wrong tries lock the account. In the browser, two new passwords that don't match are caught.
- **Forgot password by email:** the emailed link sets a new password once, unlocks the account and signs out other devices. A used, expired, altered or someone else's link changes nothing. Asking about an unknown email gets the same answer and sends nothing, and one account gets at most one email every 2 minutes. Without a mail server set up, the feature is off. The tests use a stand-in for the mail server, so real delivery is not tested.
- **Resetting a forgotten password:** whoever runs the server can set a new one with a command. It unlocks the account, signs out every device (within 30 minutes), never prints the password and leaves other accounts alone. A mismatch, a too-short password or an unknown email changes nothing.
- **The admin account** is created on the server with a command, which sets up a code from an authenticator app and one-time recovery codes. It never turns an ordinary account into an admin, a wrong code during setup creates nothing, and running it again for the admin replaces the key and recovery codes.
- **Signing in as the admin** takes the password and then a code. A recovery code works once. 5 wrong codes lock the account.
- **The admin page** lists account emails and nothing else about anyone. Everyone who is not an admin who signed in with a code gets "not found". Admin accounts aren't listed and can't be given a link.
- **Reset links from the admin page** work once, for 24 hours (emailed ones last 1 hour). Creating one is logged with the time, the admin and the account, never the link itself. In the browser, a friend sets a new password with one.
- **Too many sign-in attempts from one visitor** (more than 10 a minute) are refused for a while, for passwords and codes alike. On the staging site the visitor is told apart by the address its host passes along; elsewhere that can't be faked to get around the limit.
- The sign-in cookie can't be read by page scripts, is only sent over secure connections, isn't sent from other websites, and keeps you signed in for 30 days.

## Suggesting an exercise

- A signed-in user can suggest a strength exercise: its name, how to do it, the main and helper muscles, and the equipment needed. Sets, reps and weights aren't asked for.
- While it waits, only the person who sent it sees it, and it isn't in the exercise library, so no plan uses it.
- Only the admin can see what's waiting, approve it or reject it. Everyone else gets "not found".
- The admin can fix the details before approving. An approved exercise joins everyone's library; a rejected one stays visible to its sender, with the admin's note.
- A missing or too short or long name, a name that's already used, no description, or a muscle or equipment that isn't on the list is refused.
- One person can have at most 5 exercises waiting.

## Fitting the plan to your time

- You can pick 15, 30, 45, 60, 90 or 120 minutes per workout. Each day comes within 5 minutes of that, using the same estimate the app shows. Any other length is refused.
- Very long choices stop at 10 exercises a day, so a long general or endurance day comes out shorter than asked (about 90 and 75 minutes at most).
- When time is short, sets are cut before exercises, each exercise keeps at least 2, and a 15-minute day with a full gym is made of big lifts that work several muscles.
- When there is more time, days get more sets and more exercises.
- With no equipment, a day never runs over the time picked.
- The plan remembers the length picked.

## Keeping each user's data private

- Without signing in, you can't read or change settings, plans, today's workout, logged sets or the exercise list.
- Each user only sees and changes their own settings, their own plans, their own workouts and their own sets. Trying another user's set (to read, edit or delete it, to reuse its ID, or to log onto their plan) is refused and leaves it untouched.
- Sneaking someone else's user ID into a request is ignored: the app always uses the signed-in user.
- Deleting an account deletes that user's settings and nobody else's.

## Today's workout

The home page shows what to do today, for the user's own local date.

- **On a training day** it shows the day's name (for example "Upper body"), how many exercises and sets there are, and a rough time. The app still works out the day's main muscles (for example "Full body day: quads, chest, lats…").
- **The rough time follows one simple rule:** each set takes about 45 seconds plus a rest that depends on the goal (3 minutes for strength, 90 seconds for muscle, 60 for general fitness, 45 for endurance), rounded up to the next 5 minutes. A muscle day of 20 sets is about 45 minutes.
- **Each exercise is listed in order** with all the equipment it needs (for example "Dumbbell + Bench"), the main and helper muscles it works, and the target, for example 4 sets of 8–12. An exercise that lifts a weight but has no weight yet says so. Exercises that lift only your body never show a weight, not even in "last time" or today's sets. That includes ones that need only a bench, squat rack or pull-up bar, like pull-ups.
- **"Last time"** shows the sets from the most recent earlier workout with that exercise. Deleted sets don't count.
- **Sets already logged today** show on each exercise, each with Edit and Delete, and the page counts "7 of 20 sets done". Extra sets beyond the plan never push the count past the total.
- **On a rest day** it says so and names the next training day and its date, even when that day belongs to a newly regenerated plan.
- **An exercise is done when the sets logged today reach its planned sets** (extra sets still count as done). Until then it isn't.
- **The day is complete only when every planned set of every exercise is logged.** Then the "Workout complete" stats are worked out:
  - **sets done:** every set logged today for the day's exercises, extra sets included;
  - **total weight lifted:** reps × weight of those sets, in pounds (shown in your unit); sets that lift only your body count 0;
  - **minutes:** from the first set logged today to the last, rounded to the nearest minute;
  - **personal bests:** an exercise where today's heaviest weight beats the heaviest of every earlier workout. A tie isn't a best, and an exercise never done with a weight before has nothing to beat.
  - All of it uses only your own sets: another user lifting far more, earlier or today, changes nothing.
- **"Up next" is the next training day after today**, within a week, with its name, exercises, sets and rough time. On a rest day it matches the "next workout" named on the page. It follows a regenerated plan that starts later.
- **A coming-up day can be previewed, read-only:** its exercises with sets, reps and the weight from last time. Only the next 7 days can be previewed (not today or earlier); a rest day has nothing to preview, and someone without a plan never sees another user's.
- **The week strip runs Monday to Sunday.** An earlier day you trained on is "done", an earlier training day with nothing logged is "missed", then "today", coming-up training days, and rest days. Another user's sets never mark your days done.
- **An earlier day can be looked back at, read-only:** the sets you logged that day, in your plan's order, with that day's totals (sets, weight lifted, minutes) and your personal bests. A training day with nothing logged says it was missed, and a day off says it was a rest day. Today and future dates are refused, you must be signed in, and another user's sets never show.
- **First-time quick picks:** an exercise with no weight yet offers common weights in your unit. Dumbbells 10, 15, 20, 25 lb (5, 7.5, 10, 12.5 kg); a barbell 45, 65, 95, 135 lb (20, 30, 40, 60 kg); anything else that lifts a weight 10, 20, 30, 40 lb (5, 10, 15, 20 kg). Exercises that lift only your body get none.
- **With no plan** it says so and links to the plan page.
- **After regenerating a plan with a set already logged today,** today keeps the old plan's workout, and tomorrow shows the new one.
- **Each user only sees their own workout and sets.** Someone without a plan never sees another user's, and someone with a plan never sees another user's sets for the same exercises.
- You must be signed in, and the page must send your local date.

## Streak and history

- **The streak counts days you trained.** Days off don't break it or add to it, a missed training day ends it, a workout on a day off counts, and today doesn't end it while there's still time.
- **History lists your workouts newest first, 20 at a time,** each with sets, weight lifted and minutes, and shows your progress on each exercise.
- **History is private:** you must be signed in, and another user's sets never appear in your list, progress or streak.

## Cardio

- **Running, cycling and walking can be logged, changed and deleted,** with minutes and an optional distance. Saving the same new entry twice only logs it once.
- **Bad values are refused:** no minutes or more than a day of them, a negative distance, or a future date.
- **Cardio is private:** nobody else can see, change or delete it.
- **Cardio counts like a workout:** it keeps your streak going and shows in History and on that day in the week strip.

## Muscle heat map

- Each set counts 1 for an exercise's main muscle and half for each helper muscle. A muscle with two thirds of the top score or more is "main focus", from one third "moderate", and anything lower "light".
- With no sets, nothing is colored. A full body exercise colors every other muscle lightly.
- A rest day gets what **you** did in the three days before, without deleted sets or anything older.

- **Exercise drawings:** picking Dumbbell bench press shows two drawings, "Start" and "Press", under the muscle map, each with a description for screen readers. Goblet squat, Dumbbell Romanian deadlift, Dumbbell bent-over row, Dumbbell floor press, Dumbbell shoulder press, Dumbbell lunge, Dumbbell biceps curl, Overhead dumbbell triceps extension, Dumbbell hip thrust, Push-up, Bodyweight squat, Glute bridge, Dumbbell pullover, Bodyweight single-leg Romanian deadlift, Dumbbell calf raise, Barbell back squat, Barbell bench press, Barbell hip thrust, Decline push-up, Inverted row, Pike push-up, Plank to downward dog, Single-leg calf raise, Incline dumbbell press, Barbell deadlift, Pull-up, Chin-up, Negative pull-up, Lat pulldown, Back extension, Superman hold, Band biceps curl, Towel biceps curl, Dumbbell wrist curl, Bench dip, Leg press, Lying leg curl, Kettlebell swing, Dumbbell thruster, Burpee Diamond push-up, Dumbbell lateral raise, Reverse snow angel, Cable chest fly, Band pull-apart, Dumbbell sumo squat, Towel wring, Cable Pallof press, Side-lying hip adduction, Prone Y-T-W raise and Prone lat pulldown each show their own "Start" and end drawing too. Plank, Dead hang and Farmer's carry are holds or carries, so each shows a single drawing. Picking an exercise that has no drawing shows none. **Settings** also links to one page showing every drawing, with the exercise names in alphabetical order, so they can all be checked on a phone.
- **Slow buttons:** when logging a set takes a while, the button shows a spinner, tells screen readers it is working and cannot be tapped again, so the set is logged once. The spinner goes away when the set appears.

## Swapping an exercise for today

- Tapping **Swap exercise** on an exercise that needs equipment first asks why. "I don't have the equipment" then offers only choices that need none of it.
- Without a connection, a swap for today is saved on the device, shows right away, says it is waiting, and is sent when the connection returns. Sets already done stay with the exercise they were done with. Changing your plan still needs a connection.
- **Swap exercise** on the open card lists other exercises for the same main muscle that aren't already on today's workout. Picking one shows it in that spot, and it is still there after a reload.
- The plan itself doesn't change. Sets logged after the swap are recorded as the new exercise.
- Sets done before the swap are kept, leave fewer sets to do, and the day's total stays the same. Swapping back brings the original and its sets back.
- A set logged offline keeps the exercise it was done with; an exercise for a different muscle is refused.
- Nobody can see or change another user's swap choices, and only a listed choice is accepted.

## Editing your plan

- On the Plan page you can add an exercise to a training day or remove one, and the day's time estimate follows. Today's workout shows the change.
- If you already logged a set today, today stays as it was and the change starts tomorrow. Removing an exercise never removes its logged sets.
- Past workouts look the same after an edit.
- A training day always keeps at least one exercise.
- **Use this from now on** in the swap list also changes your plan for that weekday. It works before or after logging a set, you can change your mind, and other swaps made for today stay.
- Regenerating asks first and warns that your changes will be lost. **Keep my plan** leaves everything as it was.
- Nobody can see the choices for, or edit, another user's plan.

## Logging sets

On today's workout, each exercise has a button that logs the next set with one click.

- **One click logs the set as shown:** the reps and weight filled in. Each set is saved on its own.
- **Your reps are remembered.** The next set is filled with the number you just logged, higher or lower, also when you're offline. The next time you do the exercise, it follows last time set by set (12, 12, 9), until you log a different number. With no earlier set, it's the top of the rep range (12 for 8–12).
- **Going up in weight goes back to the plan's reps:** accept a heavier suggestion and the first set is filled with the top of the range again. Staying at the same weight keeps your reps, and for bodyweight exercises the reps you pick on the suggestion are filled in.
- **The weight and reps can be changed first.** A set is marked as "adjusted" when its reps aren't the planned reps, or when the plan has a weight and the set's weight is different. The very first weight you type for an exercise (when the plan has none yet) is a starting weight, not an adjustment.
- **The weight offered** is the one you last logged today, otherwise the one picked on the weight suggestion, otherwise the plan's weight, otherwise last time's. With none, you type a starting weight in your own unit before you can log.
- **Weights are typed in your unit** (pounds or kilograms) and stored in pounds. A weight you leave as shown keeps its exact stored value, so nothing drifts.
- **Exercises that lift only your body never take a weight.** That includes ones that need only a bench, squat rack or pull-up bar, like pull-ups. Exercises that lift a weight always need one. Reps must be between 1 and 1,000, and weights more than 0 and at most 2,000 lb.
- **Only exercises on today's workout can be logged.** An exercise from another day, or one that isn't on your plan, is refused.
- **The first set of the day starts that day's workout session; later sets join it.** Sets logged from two tabs at the same moment still end up in one session.
- **Each set gets its ID from the device**, so sending the same set twice (for example after a dropped connection) logs it only once. This also prepares for logging offline later.
- **A logged set can be edited** (its reps and weight). Whether it counts as adjusted is worked out again.
- **A logged set can be deleted.** It stops counting straight away, but is kept in the database marked as deleted. Deleting it twice is harmless, and a deleted set can't be edited.
- **Sets from any earlier day can be read back** by their owner, for example to check last week's workout.

## Offline logging and syncing

- The newest save of a set wins: an older edit is ignored, and a delete beats an older edit.
- Sets synced from a device join that day's one workout, numbered in order.
- A set still waiting can be changed without being sent twice, and today's workout shows waiting sets, edits and deletes.
- **You can't sync into someone else's sets or plan**, and nobody signed out can sync at all.

## Weight suggestions

When you start an exercise, the app suggests going up if you're ready. The rules are fixed (no AI), and they use only your own logged sets.

- **A suggestion appears only when, last time, you hit every rep in every set**, counting the top of the range (12 for 8–12, 20 for 15–20). Doing fewer sets than planned, or any set below the top, means no suggestion.
- **When you fell short,** there's no suggestion, just a note with last time's sets and "Same weight today", and the weight stays the same.
- **The choice** is a small step, a bigger step, "Stay" (last time's weight) or "Other…" (type any weight). Whatever you pick becomes today's weight for that exercise, and you can still change it on any set.
- **Step sizes depend on the equipment:** dumbbells and kettlebells +2.5 or +5 lb; a barbell +5 or +10 lb for upper body and +10 or +20 lb for legs, hips and lower back; machines, cables and bands +5 or +10 lb. When an exercise needs several things, the barbell decides first, then dumbbells or kettlebells, then machines; a bench, rack or pull-up bar never does.
- **In kilograms the steps are 1, 2.5, 5 or 10 kg**, and the buttons always show round numbers (for example 10 kg → 11 or 12.5 kg), not converted pounds.
- **Bodyweight exercises** suggest 1 or 2 more reps per set instead, and "Other…" takes reps.
- **After 3 "Stay" answers in a row** (every rep hit, but the weight didn't go up), the card becomes a quieter line, "You've hit your reps 3 times. Go up whenever you're ready", which still has "Other…". Going up starts the count again.
- **"Other…"** accepts any weight above 0 up to 2,000 lb (907.1 kg), in your own unit, and refuses 0, negative numbers and anything heavier. A weight typed in kilograms is stored as its exact value in pounds.
- **You're asked at most once per exercise per workout:** after the first set of an exercise is logged today, the suggestion is gone.
- **Exercises done before show last time's weight** as the target, instead of "no weight yet".
- **Each user's suggestions come only from their own sets.** Another user's heavier sets on the same exercise never change yours.

## Units: pounds and kilograms, miles and kilometers

- Pounds convert to kilograms and miles to kilometers exactly, and are shown rounded (weights to 0.1, distances to 0.01).
- A weight typed in kilograms shows back as exactly the same number.
- Switching back and forth between units, even ten times, never changes the saved weight or distance.
- Weights and distances show with their unit, for example "61.2 kg" or "3.1 mi".
- New users start with pounds and miles.

## The exercise library

- The app comes with a starter set of approved exercises (58 today).
- An exercise can need several pieces of equipment, and must have all of them: for example, a barbell back squat needs a barbell **and** a squat rack, and a dumbbell bench press needs dumbbells **and** a bench. Pull-ups, chin-ups and dead hangs need a pull-up bar.
- The exercise list shows every piece of equipment each exercise needs, and none for bodyweight exercises.
- Every muscle group has at least two exercises, including at least one that needs no equipment at all (not even a pull-up bar).
- **The database upgrade that made equipment a list loses nothing:** it runs on a database from before the change that also holds an extra exercise, and every exercise keeps its equipment, with the new pieces added.
- Deleting an exercise also deletes its equipment list.
- Every strength exercise lists the helper muscles it works as well as its main muscle (for the future body heat map).
- Running, cycling and walking are included as cardio.
- Users only ever see approved exercises, never ones still waiting for review.

## Building a plan (the plan rules)

Plans are built by fixed rules, never by AI. The tests check that:

- **Sets and reps follow the goal:** strength 5 × 5, muscle 4 × 8–12, endurance 3 × 15–20, general fitness 3 × 10.
- **The number of exercises per day follows the goal:** 4 for strength, 5 for muscle and general fitness, 6 for endurance.
- **The week is split by how many days you train:** 2–3 days are full body; 4 days alternate upper and lower body; 5–6 days rotate push, pull and legs.
- **Each kind of day only trains its own muscles** (for example, push days only chest, shoulders and triceps).
- **The days you pick are your training days**, shown Monday first. You must pick between 2 and 6 different days.
- **An exercise is only used when you have all of its equipment.** A barbell alone doesn't get you barbell back squats; you also need a squat rack. Exercises with no equipment are always allowed.
- **With dumbbells, a barbell and a bench but no squat rack or pull-up bar,** plans never include back squats, pull-ups, chin-ups or dead hangs, but do use the barbell bench press, incline dumbbell press and dumbbell pullover.
- **With dumbbells and a bench,** the leg slot gets a goblet squat or dumbbell lunge, and the chest slot gets dumbbell bench and incline presses (with the dumbbell floor press taking its turn).
- **Your equipment comes first.** If you pick dumbbells, every part of the day that has a dumbbell exercise gets one. A no-equipment exercise is used only where nothing with your equipment fits.
- **Picking no equipment gives exactly the plans in a saved copy**, for every goal, number of days and variety setting. #41 updated that copy on purpose: pull-up-bar exercises left the no-equipment plans and four new no-equipment pull exercises took their place.
- **Only approved strength exercises are used.**
- **No exercise appears twice in one day**, and days of the same kind use different exercises where possible.
- **Starting weights are left empty**, so the first workout asks you.
- **The same choices always give the same plan**, so plans are predictable.
- **With the real exercise list, every day is full**, for every goal and every number of days, with no equipment, with dumbbells only, with all equipment, and with dumbbells, a barbell and a bench (no rack, pull-up bar or cable).
- If there aren't enough matching exercises, days get shorter rather than failing. If a day would have none at all, you're asked to add equipment.

## Creating and changing a plan

- Your first plan starts today.
- Creating a plan with the new Bench, Squat rack and Pull-up bar choices works: with a bench and no rack you get bench exercises and never back squats; with a barbell and a squat rack you can get back squats.
- Making a plan with invalid choices explains what's wrong.
- You can't create a second plan on top of the first. You change plans by regenerating.
- **Regenerating with nothing logged today:** the new plan starts today.
- **Regenerating after you've logged a set today:** today's workout stays as it was, and the new plan starts tomorrow, so a half-done workout never mixes two plans. This also holds if you regenerate twice in one day.
- Regenerating never changes or deletes workouts you've already done.
- The app uses your own local date for "today". It refuses dates that are missing, garbled, or more than a day away from the real date.

## Opening the app

- While the app loads, the dumbbell logo and a spinning "Loading…" show right away, even if the web fonts never arrive.
- The loading screen stays until the first real screen appears, including while the app checks who is signed in.
- After 15 seconds it says loading is taking longer than usual and offers "Try again".
- If the app's files can't be downloaded, it says the app couldn't load, and "Try again" opens it once they can.

## The app itself

- The health check reports the app is healthy.
- The web pages load from any address, and unknown API addresses give a clear "not found".
- When it starts, the app sets up an empty database on its own, and the database design matches the code.
- If the database setting is missing, the app refuses to start and says why.
- Dates, times and choices are saved in a readable, sortable form, and a user can only have one workout session per day.

### Docker smoke test

Every pull request also builds the real Docker image, starts it with an empty database, and checks from the outside that:

- the app is healthy and the web pages, app files, install manifest and offline support file all load
- unknown API addresses give "not found"
- you can sign up, see who's signed in, read your settings and log out
- the app is still running afterwards and logged no errors
- with backups on, an account is still there after the stored database is thrown away and the app starts again (a folder stands in for the real backup storage)

## Not tested yet

These features aren't built yet, so they have no tests. Each one will add its tests and update this page:

- Logging sets on earlier days. The app only logs sets for today, so the tests for today's workout and weight suggestions put earlier workouts straight into the database
- The "workout finished" summary (total sets, total weight lifted, personal bests)
- Cardio logging (#22), progress history and streaks (#23)
- Submitting your own exercises for review (#24) and logging offline (#25)
- The body heat map for each workout
- The staging site deployment

## Browser protections

- Every page and API answer tells the browser to use a secure connection, not to guess file types, not to show the app inside another site, and not to pass the page address to other sites.
- The browser may only run the app's own code. The app still loads, signs up and navigates without the browser blocking anything.
- The real Docker image sends these protections too.

## Deleting an account

- It takes the right password. A wrong one deletes nothing.
- It removes the account and everything in it: units, plans, logged sets, swaps, cardio and exercise suggestions still waiting or turned down. The invite code stays used, without its note.
- An exercise of theirs that was already approved stays in the shared library.
- Nobody else's data changes.
- Afterwards they are signed out and cannot log in again.
- The admin account cannot be deleted this way.
- In a real browser, Settings asks for the password and a tick box before deleting.

## Downloading your data

- The file holds your email, units, plans, logged sets, cardio, swaps and suggested exercises.
- It never holds anyone else's data, or your password.
- Signed-out visitors get nothing.
- In a real browser, "Download my data" in Settings saves the file.

## Server error alerts

- When the server fails, the report sent to the error service says what kind of error it was and where, without email addresses, passwords, cookies, anything typed into a form, or the extra text after a "?" in an address.
- The same is true when the app records an error itself rather than crashing.
- The maintainer can send a test alert from the server, and is told if alerts are switched off.

## Privacy notice

- Someone who is not signed in can open it from the sign-up page, and it is also linked from Settings.
