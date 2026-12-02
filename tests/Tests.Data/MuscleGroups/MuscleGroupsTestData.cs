using Domain.MuscleGroups;

namespace Tests.Data.MuscleGroups;

public static class MuscleGroupsTestData
{
    public static MuscleGroup FirstTestMuscleGroup() =>
        MuscleGroup.New(MuscleGroupId.New(), "Chest");

    public static MuscleGroup SecondTestMuscleGroup() =>
        MuscleGroup.New(MuscleGroupId.New(), "Back");
}
