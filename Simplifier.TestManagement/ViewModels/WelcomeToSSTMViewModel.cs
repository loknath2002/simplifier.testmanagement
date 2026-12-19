// /*
// * Copyright (c) 2026 Loknath
// */
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Simplifier.TestManagement.Models;
using Simplifier.TestManagement.Properties;
using Simplifier.TestManagement.Services;
namespace Simplifier.TestManagement.ViewModels;

public partial class WelcomeToSSTMViewModel : ViewModelBase
{
    private readonly IPlatformServices platformServices;
    private readonly ProjectDetailsViewModel myProjectDetailsViewModel;
    private readonly IViewNavigation myViewNavigation;
    private readonly IToastMessenger myToastManager;

    [ObservableProperty]
    private string? _Greeting = "Welcome to Super Simple Test Management!";

    [ObservableProperty]
    private ObservableCollection<TestProjectModel> _RecentProjects = new ObservableCollection<TestProjectModel>();

    [ObservableProperty]
    private TestProjectModel? _SelectedRecentProject;

    [ObservableProperty]
    private string? _SubGreeting = "An AI friendly Markdown based test management tool";

    private readonly ProjectCreationWizardViewModel myProjectCreationWizardViewModel;

    public WelcomeToSSTMViewModel(IViewNavigation theViewNavigation, IPlatformServices thePlatformServices, ProjectDetailsViewModel theProjectDetailsViewModel, ProjectCreationWizardViewModel theProjectCreationWizardViewModel, IToastMessenger theToastMessenger)
    {
        myViewNavigation = theViewNavigation;
        platformServices = thePlatformServices;
        myProjectDetailsViewModel = theProjectDetailsViewModel;
        myProjectCreationWizardViewModel = theProjectCreationWizardViewModel;
        myToastManager = theToastMessenger;
        LoadRecentProjectsFromSettings();
    }

    // ------------------------------------------------------------------ navigation

    [RelayCommand]
    public async Task CreateNewProject()
    {
        myViewNavigation.Navigate(this, myProjectCreationWizardViewModel);
    }

    [RelayCommand]
    public async Task OpenExistingProject()
    {
        string? theExistingPath = await platformServices.OpenFolderDialogAsync().ConfigureAwait(false);
        if (string.IsNullOrEmpty(theExistingPath))
        {
            return;
        }

        TestProjectModel aProject;
        try
        {
            aProject = TestProjectModel.FromFullPath(theExistingPath);
        }
        catch (Exception anException) when (anException is ArgumentException or NotSupportedException or IOException)
        {
            myToastManager.Warning("Invalid Project Folder", "Select a project folder that is not a filesystem root.");
            return;
        }

        if (NavigateToProject(aProject))
        {
            AddAndSaveRecentProject(theExistingPath);
            myToastManager.Success("Project Opened", "Project opened successfully.");
        }
    }

    [RelayCommand]
    public void OpenRecentProject(TestProjectModel project)
    {
        if (NavigateToProject(project))
        {
            AddAndSaveRecentProject(project.ProjectPath);
        }
    }

    partial void OnSelectedRecentProjectChanged(TestProjectModel? value)
    {
        if (value is null)
        {
            return;
        }
        
        OpenRecentProjectCommand.Execute(value);
        // Clear selection so re-selecting the same entry works next time
        SelectedRecentProject = null;
    }

    private bool NavigateToProject(TestProjectModel project)
    {
        if (!project.Validate())
        {
            myToastManager.Warning("Invalid Project Folder", "The project folder details are invalid.");
            return false;
        }

        if (!myProjectDetailsViewModel.LoadTests(project))
        {
            return false;
        }

        myViewNavigation.Navigate(this, myProjectDetailsViewModel);
        return true;
    }

    private void LoadRecentProjectsFromSettings()
    {
        RecentProjects.Clear();
        StringCollection? saved = Settings.Default.RecentProjects;
        if (saved == null) return;

        foreach (string? entry in saved)
        {
            if (!string.IsNullOrWhiteSpace(entry) && Directory.Exists(entry))
            {
                try
                {
                    RecentProjects.Add(TestProjectModel.FromFullPath(entry));
                }
                catch (Exception anException) when (anException is ArgumentException or NotSupportedException or IOException)
                {
                    myToastManager.Warning("Recent Project Skipped", "A saved recent-project path is invalid and was skipped.");
                }
            }
        }
    }

    internal static void AddAndSaveRecentProject(string path)
    {
        StringCollection collection = Settings.Default.RecentProjects ?? new StringCollection();

        // Remove existing occurrence so we can move it to the front
        collection.Remove(path);
        collection.Insert(0, path);

        int max = Settings.Default.MaxRecentProjects > 0 ? Settings.Default.MaxRecentProjects : 10;
        while (collection.Count > max)
        {
            collection.RemoveAt(collection.Count - 1);
        }

        Settings.Default.RecentProjects = collection;
        Settings.Default.Save();
    }
}