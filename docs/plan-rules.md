# Plan rules

How the app builds a workout plan. The reasons are in [decision 0004](decisions/0004-rules-based-plans.md).

Plans are built by fixed rules, not AI. The rules live in `src/WorkoutTracker.Api/Services/Planning/PlanRules.cs` and the generator in `PlanGenerator.cs` next to it. The generator is pure logic: it takes the exercise library and the user's choices and returns an unsaved plan.

- **Training days:** the user picks 2 to 6 different weekdays. Each picked day becomes a plan day; the others are rest days.
- **Split:** 2–3 days are full body; 4 days alternate upper body and lower body; 5–6 days repeat push, pull, legs. Days are assigned in Monday-first order.
- **Sets and reps by focus:** Strength 5×5, Muscle 4×8–12, Endurance 3×15–20, General 3×10. A planned exercise stores the low end of the range; the range is shown from the plan's focus.
- **Exercises per day by focus:** Strength 4, Muscle 5, General 5, Endurance 6.
- **Equipment choices:** Dumbbell, Barbell, Kettlebell, Machine, Cable, Resistance band, Bench, Squat rack and Pull-up bar. Bodyweight is always included. "Bench" is a bench you can press from (uprights are fine); it also covers incline exercises.
- **Which exercises:** only Approved, strength exercises. An exercise lists every piece of equipment it needs (stored in the `ExerciseEquipment` table; no rows means bodyweight), and is used only when the user has **all** of it. For example, Barbell back squat needs Barbell + Squat rack, Barbell bench press needs Barbell + Bench (no rack), and pull-ups need a Pull-up bar. The user's equipment comes first: bodyweight exercises are used only where nothing with their equipment fits. A user who picks no equipment gets bodyweight exercises.
- **Muscles per day type** (slots in pick order; "/" means either):
  - Full body: quads, chest, lats/upper back, hamstrings/glutes, shoulders, core/full body
  - Upper body: chest, lats/upper back, shoulders, biceps, triceps
  - Lower body and legs: quads, hamstrings, glutes, calves, core, lower back/adductors
  - Push: chest, shoulders, triceps
  - Pull: lats, upper back, biceps, forearms
- **Picking:** each day type has an ordered list of muscle slots (above). The day takes the next exercise for each slot in turn (sorted by name) until it is full, never repeating an exercise in the same day. For each slot it first looks for an unused exercise that needs equipment (all of which the user has), and takes a bodyweight one only when none is left. Days of the same type carry on down the list, so they vary when the library has enough exercises. An optional seed changes where each list starts; the same inputs always give the same plan.
- **Starting weight:** empty. The first session asks for the weight used. Exercises that lift only your body never have one, including ones that need only a bench, squat rack or pull-up bar.
- **Not enough exercises:** a day that cannot be filled gets fewer exercises. A day with no matching exercises at all is an error asking for more equipment. With the seeded library, every day is full, with bodyweight only, dumbbells only, all equipment, or dumbbells + barbell + bench (no rack, pull-up bar or cable).
