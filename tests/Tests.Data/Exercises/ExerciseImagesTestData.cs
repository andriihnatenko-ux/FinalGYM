using Domain.Exercises;

namespace Tests.Data.Exercises;

public static class ExerciseImagesTestData
{
    public static ExerciseImage FirstTestExerciseImage(ExerciseId exerciseId) =>
        ExerciseImage.New(ExerciseImageId.New(), "first-test-image.png", exerciseId);

    public static ExerciseImage SecondTestExerciseImage(ExerciseId exerciseId) =>
        ExerciseImage.New(ExerciseImageId.New(), "second-test-image.jpg", exerciseId);
}
