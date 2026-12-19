// /*
// * Copyright (c) 2026 Loknath
// */
using System;
using System.Collections.Generic;
using System.IO;
using Simplifier.TestManagement.Models;
using Simplifier.Serilog;

namespace Simplifier.TestManagement.Services;

public class StorageServiceImpl : IStorageService
{
    private readonly ITestCaseRendererFactory theRendererFactory;
    private readonly IToastMessenger myToastMessenger;
    private readonly LoggerDetail myLogger = new LoggerDetail(typeof(StorageServiceImpl));

    public StorageServiceImpl(ITestCaseRendererFactory theRendererFactory, IToastMessenger theToastMessenger)
    {
        this.theRendererFactory = theRendererFactory;
        myToastMessenger = theToastMessenger;
    }

    public bool Save(TestCaseModel theOriginalPath, TestCaseModel theNewPath, string theContent)
    {
        return Save(theOriginalPath.StoragePath(), theNewPath.StoragePath(), theContent);
    }
    
    public bool Save(string theOriginalPath, string theNewPath, string theContent)
    {
        string aTempPath = Path.Combine(Paths.TempPath, Guid.NewGuid().ToString());
        File.WriteAllText(aTempPath, theContent);
        if (theOriginalPath == theNewPath)
        {
            File.Move(aTempPath, theOriginalPath, true);
        }
        else
        {
            File.Move(aTempPath, theOriginalPath, true);
            File.Move(theOriginalPath, theNewPath, true);
        }
        
        return true;
    }

    public IEnumerable<TestCaseModel> Load(string theProjectDirectory)
    {
        var aFiles = Directory.GetFiles(theProjectDirectory, "*.md");
        foreach (var aFile in aFiles)
        {
            TestCaseModel? aModel = TryReadTestCase(aFile);
            if (aModel != null)
            {
                yield return aModel;
            }
        }
    }

    private TestCaseModel? TryReadTestCase(string theFile)
    {
        try
        {
            string aContent = File.ReadAllText(theFile);
            var aTarget = new TestCaseTarget(aContent, theFile);
            var aRenderer = theRendererFactory.Create(aTarget);
            return aRenderer.Read(aTarget);
        }
        catch (Exception anException) when (anException is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            using var aTrace = new LogScope(myLogger, "TryReadTestCase");
            aTrace.Error(anException, $"Could not read test case file '{theFile}'.");
            myToastMessenger.Warning("Test Case Skipped", $"Could not read '{Path.GetFileName(theFile)}'. Check that the file is accessible.");
            return null;
        }
        catch (Exception anException) when (anException is TestCaseReadException or NotSupportedException or ArgumentException or IndexOutOfRangeException)
        {
            using var aTrace = new LogScope(myLogger, "TryReadTestCase");
            aTrace.Error(anException, $"Could not parse test case file '{theFile}'.");
            myToastMessenger.Warning("Test Case Skipped", $"'{Path.GetFileName(theFile)}' is corrupt or uses an unsupported format.");
            return null;
        }
    }

    public void Delete(string theStoragePath)
    {
        if (File.Exists(theStoragePath))
        {
            File.Delete(theStoragePath);
        }
    }
}