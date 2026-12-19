// /*
// * Copyright (c) 2026 Loknath
// */
using Simplifier.TestManagement.Services;
using Simplifier.TestManagement.Models;
using Simplifier.Serilog;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Linq;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Collections.Generic;
using System.ComponentModel;
using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls.Notifications;

namespace Simplifier.TestManagement.ViewModels;

public partial class ProjectDetailsViewModel : ViewModelBase
{
#region Fields

    private const int TestTabIndex = 1;

    private readonly LoggerDetail myLogDetail = new LoggerDetail(typeof(ProjectDetailsViewModel));
    private readonly ITestCaseRendererFactory myRendererFactory;
    private readonly ISharedContext mySharedContext;
    private readonly IStorageService myStorageService;
    private readonly HashSet<TestCaseModel> myObservedTestCases = [];

    [ObservableProperty]
    private ObservableCollection<TestStepResultModel> _ActiveRunSteps = new ObservableCollection<TestStepResultModel>();

    [ObservableProperty]
    private TestProjectModel? _CurrentProject;

    [ObservableProperty]
    private TestCaseModel? _SelectedRunTestCase;

    [ObservableProperty]
    private int _SelectedTabIndex;

    [ObservableProperty]
    private TestCaseModel? _SelectedTestCase;

    private readonly IToastMessenger myToastManager;
    private readonly IPlatformServices myPlatformServices;

    #endregion
#region Construction / Destruction

    public ProjectDetailsViewModel(
        IToastMessenger theToastManager,
        IStorageService storageService, ITestCaseRendererFactory rendererFactory, ISharedContext sharedContext, IPlatformServices platformServices)
    {
        myToastManager = theToastManager;
        myStorageService = storageService;
        myRendererFactory = rendererFactory;
        mySharedContext = sharedContext;
        myPlatformServices = platformServices;
        Tests.CollectionChanged += OnTestsCollectionChanged;
    }

#endregion
#region Properties

    public bool IsAddStepVisible => SelectedTabIndex == TestTabIndex;

    public IEnumerable<TestCaseStatus> TestCaseStatuses => Enum.GetValues<TestCaseStatus>();

    public ObservableCollection<TestCaseModel> Tests { get; } = new ObservableCollection<TestCaseModel>();

    public ObservableCollection<TestCaseModel> SortedTests { get; } = new ObservableCollection<TestCaseModel>();

    public IEnumerable<TestStepStatus> TestStepStatuses => Enum.GetValues<TestStepStatus>();

    #endregion
#region Members

    private void OnTestsCollectionChanged(object? theSender, NotifyCollectionChangedEventArgs theEventArgs)
    {
        if (theEventArgs.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (TestCaseModel aTestCase in myObservedTestCases)
            {
                aTestCase.PropertyChanged -= OnTestCasePropertyChanged;
            }

            myObservedTestCases.Clear();
        }
        else
        {
            if (theEventArgs.OldItems != null)
            {
                foreach (TestCaseModel aTestCase in theEventArgs.OldItems)
                {
                    aTestCase.PropertyChanged -= OnTestCasePropertyChanged;
                    myObservedTestCases.Remove(aTestCase);
                }
            }

            if (theEventArgs.NewItems != null)
            {
                foreach (TestCaseModel aTestCase in theEventArgs.NewItems)
                {
                    if (myObservedTestCases.Add(aTestCase))
                    {
                        aTestCase.PropertyChanged += OnTestCasePropertyChanged;
                    }
                }
            }
        }

        SynchronizeSortedTests();
    }

    private void OnTestCasePropertyChanged(object? theSender, PropertyChangedEventArgs theEventArgs)
    {
        if (theEventArgs.PropertyName is nameof(TestCaseModel.Id) or nameof(TestCaseModel.Name))
        {
            SynchronizeSortedTests();
        }
    }

    private void SynchronizeSortedTests()
    {
        List<TestCaseModel> aSortedTests = Tests
            .OrderBy(aTestCase => aTestCase.Id)
            .ThenBy(aTestCase => aTestCase.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        for (int i = SortedTests.Count - 1; i >= 0; i--)
        {
            if (!aSortedTests.Contains(SortedTests[i]))
            {
                SortedTests.RemoveAt(i);
            }
        }

        for (int i = 0; i < aSortedTests.Count; i++)
        {
            if (i < SortedTests.Count && ReferenceEquals(SortedTests[i], aSortedTests[i]))
            {
                continue;
            }

            int aCurrentIndex = SortedTests.IndexOf(aSortedTests[i]);
            if (aCurrentIndex >= 0)
            {
                SortedTests.Move(aCurrentIndex, i);
            }
            else
            {
                SortedTests.Insert(i, aSortedTests[i]);
            }
        }
    }

    public bool LoadTests(TestProjectModel project)
    {
        List<TestCaseModel> aLoadedTests;
        try
        {
            aLoadedTests = myStorageService.Load(project.ProjectPath).ToList();
        }
        catch (Exception anException) when (anException is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or NotSupportedException)
        {
            myToastManager.Error("Project Load Failed", "Could not access the project folder. Check the path and permissions.");
            return false;
        }

        mySharedContext.OriginalTestCases.Clear();
        Tests.Clear();
        CurrentProject = project;
        foreach (TestCaseModel aModel in aLoadedTests)
        {
            AddToVisibleAndInvisibleLists(aModel);
        }

        BuildIndexableIndex();
        return true;
    }

    [RelayCommand]
    private void AddStep()
    {

        SelectedTestCase?.Steps.Add(new TestStepModel(SelectedTestCase.Steps.Count + 1, "", ""));
    }

    private void AddToVisibleAndInvisibleLists(TestCaseModel aNewTestCase)
    {
        if (!Tests.Contains(aNewTestCase))
        {
            Tests.Add(aNewTestCase);
        }

        mySharedContext.OriginalTestCases[aNewTestCase.UniqueId] = aNewTestCase.DeepCopy();
    }

    private void BuildIndexableIndex()
    {

    }

    [RelayCommand]
    private void CreateNewTestCase()
    {
        if (CurrentProject == null)
        {
            return;
        }

        var aNewTestCase = new TestCaseModel(CurrentProject, new TestCaseMetadataModel());
        {
            aNewTestCase.MetaData.Date = DateOnly.FromDateTime(DateTime.Now);
            aNewTestCase.MetaData.Status = TestCaseStatus.Draft;
        }

        IEnumerable<TestCaseModel> aTestIds = Tests.Where(x => x.Id > 0).ToList();
        if (!aTestIds.Any())
        {
            aNewTestCase.Id = 1;
        }
        else
        {
            aNewTestCase.Id = aTestIds.Max(x => x.Id) + 1;
        }

        AddToVisibleAndInvisibleLists(aNewTestCase);
        SelectedTestCase = aNewTestCase;
    }

    [RelayCommand]
    private async Task DeleteTestCase()
    {
        if (SelectedTestCase == null)
        {
            return;
        }

        TestCaseModel aTestCaseToDelete = SelectedTestCase;
        bool result = await myPlatformServices.ShowYesNoDialog("Delete Test Case", "Are you sure you want to delete this test case?", NotificationType.Warning).ConfigureAwait(true);
        if (!result)
        {
            return;
        }

        try
        {
            myStorageService.Delete(aTestCaseToDelete.StoragePath());
        }
        catch (Exception anException) when (anException is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or NotSupportedException)
        {
            myToastManager.Error("Delete Failed", "Could not delete the test case. Check that the file is accessible.");
            return;
        }

        Tests.Remove(aTestCaseToDelete);
        mySharedContext.OriginalTestCases.Remove(aTestCaseToDelete.UniqueId);
        if (SelectedTestCase == aTestCaseToDelete)
        {
            SelectedTestCase = null;
        }
        myToastManager.Success("Deleted", "Test case deleted successfully.");
    }

    partial void OnSelectedRunTestCaseChanged(TestCaseModel? value)
    {
        ActiveRunSteps.Clear();
        if (value == null) return;
        foreach (TestStepModel step in value.Steps)
        {
            ActiveRunSteps.Add(new TestStepResultModel(step.Number, TestStepStatus.Pending)
            {
                Procedure = step.Procedure,
                ExpectedResult = step.ExpectedResult
            });
        }
    }

    partial void OnSelectedTabIndexChanged(int value)
    {
        OnPropertyChanged(nameof(ProjectDetailsViewModel.IsAddStepVisible));
    }

    [RelayCommand]
    private void RemoveStep(TestStepModel step)
    {
        if (SelectedTestCase == null)
        {
            return;
        }

        SelectedTestCase.Steps.Remove(step);
        myToastManager.Success("Step Removed", "Test step removed successfully.");

        for (int i = 0; i < SelectedTestCase.Steps.Count; i++)
        {
            SelectedTestCase.Steps[i].Number = i + 1;
        }
    }

    [RelayCommand]
    private void SaveRun()
    {
        using var aTrace = new LogScope(myLogDetail);
        TestCaseModel? aModel = SelectedRunTestCase;
        if (aModel == null || ActiveRunSteps.Count == 0)
        {
            myToastManager.Warning("Save aborted", "No test case selected or no active steps.");
            aTrace.Warning("SaveRun aborted: no test case selected or no active steps.");
            return;
        }

        // Validate all step results – Note is required when Status is Fail
        bool aValid = true;
        foreach (TestStepResultModel result in ActiveRunSteps)
        {
            bool aStepValid = result.Validate();
            if (!aStepValid)
            {
                aTrace.Warning($"Step {result.StepNumber} validation failed: {string.Join("|", result.GetErrors().Select(x => x.ErrorMessage))}");
            }
            aValid &= aStepValid;
        }

        if (!aValid)
        {
            myToastManager.Warning("Save aborted", "One or more step results failed validation.");
            aTrace.Warning("SaveRun aborted: one or more step results failed validation.");
            return;
        }

        var aRun = new TestRun(DateTime.Now);
        foreach (TestStepResultModel result in ActiveRunSteps)
        {
            aRun.Results.Add(result);
        }

        aModel.TestRuns.Add(aRun);
        if (StoreTestCase(aModel))
        {
            myToastManager.Error("Save Failed", "Could not save the test run. Check the project folder and permissions.");
            return;
        }

        myToastManager.Success("Saved", "Test run saved successfully.");
        OnSelectedRunTestCaseChanged(SelectedRunTestCase);
    }

    [RelayCommand]
    private void SaveTestCase()
    {
        using var aTrace = new LogScope(myLogDetail);
        TestCaseModel? aSelectedTestRef = SelectedTestCase;
        if (aSelectedTestRef == null)
        {
            return;
        }

        bool aStepsValid = true;
        foreach (TestStepModel aStep in aSelectedTestRef.Steps)
        {
            aStepsValid &= aStep.Validate();
        }

        if (!aSelectedTestRef.Validate())
        {
            aTrace.Warning($"Test input has errors, {string.Join("|", aSelectedTestRef.GetErrors().Select(x => x.ErrorMessage))}");
            return;
        }

        if (!aStepsValid)
        {
            SelectedTabIndex = TestTabIndex;
            aTrace.Warning("Test Steps has errors.");
            return;
        }

        if (StoreTestCase(aSelectedTestRef))
        {
            myToastManager.Error("Save Failed", "Could not save the test case.");
            return;
        }
        
        AddToVisibleAndInvisibleLists(aSelectedTestRef);
        BuildIndexableIndex();
        myToastManager.Success("Saved", "Test case saved successfully.");
        aTrace.Info("Test case saved successfully.");
    }
    private bool StoreTestCase(TestCaseModel aSelectedTestRef)
    {
        using var aTrace = new LogScope(myLogDetail);
        if (!mySharedContext.OriginalTestCases.ContainsKey(aSelectedTestRef.UniqueId))
        {
            aTrace.Error($"Original test case not found: {aSelectedTestRef.UniqueId}");
            return true;
        }

        try
        {
            ITestCaseRenderer renderer = myRendererFactory.Create(aSelectedTestRef);
            TestCaseTarget target = renderer.Write(aSelectedTestRef);
            if (!myStorageService.Save(mySharedContext.OriginalTestCases[aSelectedTestRef.UniqueId], aSelectedTestRef, target.Content))
            {
                aTrace.Error($"Storage service reported a save failure for test case {aSelectedTestRef.Id}.");
                return true;
            }

            return false;
        }
        catch (Exception anException) when (anException is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or NotSupportedException)
        {
            aTrace.Error($"Could not save test case {aSelectedTestRef.Id}: {anException.Message}");
            return true;
        }
    }

    #endregion
}