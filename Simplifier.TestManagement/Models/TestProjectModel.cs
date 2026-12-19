// /*
// * Copyright (c) 2026 Loknath
// */
using System.ComponentModel.DataAnnotations;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Simplifier.TestManagement.Validators;
namespace Simplifier.TestManagement.Models;

using System;

public partial class TestProjectModel : ObservableValidator
{

    public TestProjectModel()
    {
        
    }
    
    public TestProjectModel(string theDirectoryPath, string theProjectName)
    {
        this.DirectoryPath = theDirectoryPath;
        this.Name = theProjectName;
    }

    public static TestProjectModel FromFullPath(string theDirectoryAndProjectPath)
    {
        if (string.IsNullOrWhiteSpace(theDirectoryAndProjectPath))
        {
            throw new ArgumentException("A project directory path is required.", nameof(theDirectoryAndProjectPath));
        }

        string aCleanedPath = Path.TrimEndingDirectorySeparator(theDirectoryAndProjectPath);
        string? aDirectoryPath = Path.GetDirectoryName(aCleanedPath);
        string aProjectName = Path.GetFileName(aCleanedPath);
        if (string.IsNullOrWhiteSpace(aProjectName))
        {
            throw new ArgumentException("Select a project folder, not a filesystem root.", nameof(theDirectoryAndProjectPath));
        }

        return new TestProjectModel(aDirectoryPath ?? string.Empty, aProjectName);
    }
    
    [Required(ErrorMessage = "Project path is required")]
    [NotifyDataErrorInfo]
    [ObservableProperty]
    [InvalidCharacters(isPath: true, ErrorMessage = "Project path contains invalid characters")]
    private string _DirectoryPath;

    [Required(ErrorMessage = "Project name is required")]
    [NotifyDataErrorInfo]
    [ObservableProperty]
    [InvalidCharacters(isPath: false, ErrorMessage = "Project name contains invalid characters")]
    private string _Name;

    public string ProjectPath => Path.Combine(this.DirectoryPath, this.Name);
    
    internal bool Validate()
    {
        this.ValidateAllProperties();
        return !this.HasErrors;
    }
}