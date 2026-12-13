using System.Collections.Generic;

namespace Sprint2.Training
{
    // One point at which a player can begin with a fresh arena.
    public readonly struct CourseStep
    {
        public readonly int Chapter, Exercise;
        public readonly TrainingStage Stage;

        public CourseStep(int chapter, int exercise, TrainingStage stage = TrainingStage.PlaceRobot)
        {
            Chapter = chapter;
            Exercise = exercise;
            Stage = stage;
        }

        public bool IsFoundation => TrainingCourse.Get(Chapter, Exercise).Task == CourseTask.Foundation;

        public string Title => IsFoundation ? Stage switch
        {
            TrainingStage.PlaceRobot => "Поставь и поверни робота",
            TrainingStage.CreateRule => "Собери первое правило",
            TrainingStage.AssignRule => "Передай роботу программу",
            TrainingStage.PaintWall => "Заряди стену краской",
            TrainingStage.PushWall => "Толкни стену и закрась землю",
            TrainingStage.Rescue => "Спаси робота на чужой краске",
            TrainingStage.DefeatRobot => "Перехвати соперника",
            TrainingStage.DestroyBase => "Разруши красную базу",
            _ => TrainingCourse.Get(Chapter, Exercise).Title
        } : TrainingCourse.Get(Chapter, Exercise).Title;

        internal bool Valid => Chapter >= 0 && Chapter < TrainingCourse.ChapterCount &&
            Exercise >= 0 && Exercise < TrainingCourse.ExerciseCount(Chapter) &&
            (IsFoundation ? Stage >= TrainingStage.PlaceRobot && Stage < TrainingStage.Won : Stage == TrainingStage.PlaceRobot);

        internal static CourseStep Current => new(TrainingSession.Chapter, TrainingSession.Exercise,
            TrainingSession.Chapter == 0 ? (TrainingSession.Stage == TrainingStage.Won ?
                TrainingStage.DestroyBase : TrainingSession.Stage) : TrainingStage.PlaceRobot);

        internal static IEnumerable<CourseStep> All()
        {
            for (int chapter = 0; chapter < TrainingCourse.ChapterCount; chapter++)
                for (int exercise = 0; exercise < TrainingCourse.ExerciseCount(chapter); exercise++)
                {
                    var first = new CourseStep(chapter, exercise);
                    if (first.IsFoundation)
                        for (var stage = TrainingStage.PlaceRobot; stage < TrainingStage.Won; stage++)
                            yield return new CourseStep(chapter, exercise, stage);
                    else yield return first;
                }
        }
    }
}
