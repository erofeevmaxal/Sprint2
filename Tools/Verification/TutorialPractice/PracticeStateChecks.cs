using System;
using Sprint2.Presentation.Tutorial;
using UnityEngine;

public static class PracticeStateChecks
{
    public static string Run()
    {
        CheckFreshAssignment();
        CheckShooter();
        CheckRoute();
        CheckInterruptionsAndRetry();
        CheckPendingSlotShift();
        return "PASS: practice fresh assignment, identity isolation, observed attacks, route completion/stationary wait, duplicate time, interruptions, retry, pending slot-shift isolation and terminal state preservation.";
    }

    private static void CheckFreshAssignment()
    {
        var old = Robot(PracticeProgramKind.Shooter);
        var state = new TutorialPracticeState();
        state.Begin(TutorialExercise.Shooter, 2, "Стрелок", Frame(0, old));
        old.AttackReadyAt = 50;
        state.Observe(Frame(1, old));
        Require(state.Status == TutorialPracticeStatus.WaitingForAssignment && state.CompletedSteps == 1,
            "An already assigned program received credit.");

        var wrong = Robot(PracticeProgramKind.Shooter);
        wrong.IsCommon = false;
        state.Observe(Frame(2, wrong));
        Require(state.Status == TutorialPracticeStatus.WaitingForAssignment, "Wrong robot kind was accepted.");
        wrong.IsCommon = true;
        wrong.ProgramSlot = 3;
        state.Observe(Frame(3, wrong));
        Require(state.Status == TutorialPracticeStatus.WaitingForAssignment, "Another tab was accepted.");
        wrong.ProgramSlot = 2;
        wrong.ProgramKind = PracticeProgramKind.None;
        state.Observe(Frame(4, wrong));
        Require(state.Status == TutorialPracticeStatus.WaitingForAssignment, "Modified program was accepted.");
        wrong.ProgramKind = PracticeProgramKind.Shooter;
        state.Observe(Frame(5, wrong));
        Require(state.Status == TutorialPracticeStatus.Observing && state.RobotKey == wrong.RobotKey,
            "Fresh matching assignment was not accepted.");
    }

    private static void CheckShooter()
    {
        var robot = Robot(PracticeProgramKind.Shooter);
        robot.InDefaultState = true;
        robot.AttackReadyAt = 100;
        var state = Begin(TutorialExercise.Shooter);
        state.Observe(Frame(1, robot));
        Require(state.CompletedSteps == 2, "Attack data present at binding must not count.");
        var future = robot;
        future.AttackReadyAt = 1000;
        state.Observe(Frame(1, future));
        Require(state.CompletedSteps == 2, "Duplicate simulation time received credit.");
        for (int i = 1; i <= 3; i++)
        {
            robot.AttackReadyAt = 100 + i;
            state.Observe(Frame(1 + i, robot));
        }
        Require(state.Status == TutorialPracticeStatus.Observing && state.CompletedSteps == 4,
            "Three attacks without observed wait should not complete the task.");
        robot.IsWaitStep = true;
        state.Observe(Frame(5, robot));
        Require(state.Status == TutorialPracticeStatus.Completed && state.CompletedSteps == 5, "Shooter did not complete.");
        state.Observe(new PracticeFrame());
        state.Interrupt("late interruption");
        Require(state.Status == TutorialPracticeStatus.Completed, "Completed state was overwritten.");
    }

    private static void CheckRoute()
    {
        var robot = Robot(PracticeProgramKind.Route);
        robot.IsMoveStep = robot.Moving = true;
        var state = Begin(TutorialExercise.Route);
        state.Observe(Frame(1, robot));
        Require(state.CompletedSteps == 3, "Route start was not observed.");
        robot.Collided = true;
        state.Observe(Frame(100, robot));
        Require(state.Status == TutorialPracticeStatus.Observing && state.CompletedSteps == 3,
            "Elapsed time at an obstacle completed a route.");
        robot.IsMoveStep = robot.Moving = robot.Collided = false;
        robot.InDefaultState = robot.IsWaitStep = true;
        robot.Position = new Vector2(3, 0);
        state.Observe(Frame(101, robot));
        Require(state.CompletedSteps == 4, "Final state was not recognized.");
        state.Observe(Frame(101, robot));
        Require(state.Status == TutorialPracticeStatus.Observing, "Paused time completed the final wait.");
        robot.Position += new Vector2(0.1f, 0);
        state.Observe(Frame(101.8, robot));
        state.Observe(Frame(102.1, robot));
        Require(state.Status == TutorialPracticeStatus.Observing, "External displacement did not restart stationary wait.");
        robot.IsWaitStep = false; // The default-state loop can briefly have no current block.
        state.Observe(Frame(102.9, robot));
        Require(state.Status == TutorialPracticeStatus.Completed, "Stable default state did not complete after a second.");

        var late = Begin(TutorialExercise.Route);
        robot.IsWaitStep = true;
        late.Observe(Frame(1, robot));
        late.Observe(Frame(2.1, robot));
        Require(late.Status == TutorialPracticeStatus.Completed,
            "A fresh exact route seen first in its final state should support low-frame-rate observation.");
    }

    private static void CheckInterruptionsAndRetry()
    {
        var robot = Robot(PracticeProgramKind.Shooter);
        var state = Begin(TutorialExercise.Shooter);
        state.Observe(Frame(1, robot));
        var other = robot;
        other.RobotKey++;
        state.Observe(Frame(2, other));
        Require(state.Status == TutorialPracticeStatus.Interrupted, "Observation moved to another robot after loss.");
        state.Observe(Frame(3, robot));
        Require(state.Status == TutorialPracticeStatus.Interrupted, "Interrupted attempt resumed by itself.");
        state.Retry(Frame(4, robot));
        state.Observe(Frame(5, robot));
        Require(state.Status == TutorialPracticeStatus.WaitingForAssignment, "Retry accepted the previous assignment.");
        robot.Program = new object();
        state.Observe(Frame(6, robot));
        Require(state.Status == TutorialPracticeStatus.Observing, "Retry did not accept a new assignment.");
        robot.Program = new object();
        state.Observe(Frame(7, robot));
        Require(state.Status == TutorialPracticeStatus.Interrupted, "Reassignment was not detected.");

        state = Begin(TutorialExercise.Shooter);
        var nextRound = Frame(1);
        nextRound.Round++;
        state.Observe(nextRound);
        Require(state.Status == TutorialPracticeStatus.Interrupted, "Round change was ignored.");
        state = Begin(TutorialExercise.Route);
        state.Observe(new PracticeFrame());
        Require(state.Status == TutorialPracticeStatus.Interrupted, "Missing world was ignored.");
        state.Reset();
        Require(!state.HasExercise && !state.Active && state.CompletedSteps == 0, "Reset left progress.");

        state = Begin(TutorialExercise.Shooter);
        state.UpdateProgramTab(2, "Переименовано");
        robot.ProgramSlot = 2;
        state.Observe(Frame(1, robot));
        Require(state.Status == TutorialPracticeStatus.Observing && state.ProgramName == "Переименовано",
            "Renaming the same tab lost the pending attempt.");
        robot.ProgramSlot = 1;
        state.UpdateProgramTab(1, "Переименовано");
        state.Observe(Frame(2, robot));
        Require(state.Status == TutorialPracticeStatus.Observing, "Same program reference was mistaken for reassignment after a slot shift.");
    }

    private static void CheckPendingSlotShift()
    {
        var other = Robot(PracticeProgramKind.Shooter);
        var state = new TutorialPracticeState();
        state.Begin(TutorialExercise.Shooter, 3, "Учебная вкладка", Frame(0, other));
        other.Program = new object(); // A fresh assignment from the previous neighboring tab.
        state.UpdateProgramTab(2, "Учебная вкладка"); // UI shifted; ECS still reports old slot 2.
        state.Observe(Frame(1, other));
        Require(state.Status == TutorialPracticeStatus.Interrupted && state.RobotKey == 0 && state.CompletedSteps == 1,
            "Stale ECS slot bound the waiting practice to another tab's fresh assignment.");

        state.Retry(Frame(2, other));
        state.Observe(Frame(3, other));
        Require(state.Status == TutorialPracticeStatus.WaitingForAssignment,
            "Retry did not baseline the neighboring robot's already assigned snapshot.");
        other.ProgramSlot = 1; // The delayed simulation slot shift finally arrives.
        state.Observe(Frame(4, other));
        Require(state.Status == TutorialPracticeStatus.WaitingForAssignment, "Delayed slot shift resumed the wrong robot.");
        var intended = Robot(PracticeProgramKind.Shooter);
        intended.RobotKey++;
        state.Observe(Frame(5, other, intended));
        Require(state.Status == TutorialPracticeStatus.Observing && state.RobotKey == intended.RobotKey,
            "Fresh assignment to the intended tab did not start observation after retry.");
    }

    private static TutorialPracticeState Begin(TutorialExercise exercise)
    {
        var state = new TutorialPracticeState();
        state.Begin(exercise, 2, "Учебная вкладка", Frame(0));
        return state;
    }

    private static PracticeRobotSample Robot(PracticeProgramKind kind) => new PracticeRobotSample
    {
        RobotKey = 12,
        Program = new object(),
        ProgramSlot = 2,
        IsCommon = true,
        ProgramKind = kind,
        Stamina = 100,
        MaxStamina = 100
    };

    private static PracticeFrame Frame(double time, params PracticeRobotSample[] robots) => new PracticeFrame
    {
        Ready = true,
        Running = true,
        Round = 1,
        Time = time,
        Robots = robots
    };

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
