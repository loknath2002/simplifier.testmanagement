// /*
// * Copyright (c) 2026 Loknath
// */
using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
namespace Simplifier.TestManagement.Models;

public partial class TestCaseMetadataModel : ObservableValidator
{

    [ObservableProperty]
    private string _Author = string.Empty;

    [ObservableProperty]
    private DateOnly _Date = DateOnly.FromDateTime(DateTime.Now);

    [ObservableProperty]
    private TestCaseStatus _Status = TestCaseStatus.Draft;

    [ObservableProperty]
    private ObservableCollection<string> _Tags = [];

    public string TagsString
    {
        get => string.Join(", ", Tags);
        set
        {
            Tags.Clear();
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            foreach (string aTag in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                Tags.Add(aTag);
            }
        }
    }
}