using System;
using System.Collections.Generic;

[Serializable]
public class QrUsageState
{
    public List<QrGameUsageState> games;
    public List<QrReplacementMemoEntry> replacementHistory = new();
}

[Serializable]
public class QrGameUsageState
{
    public string gameKey;
    public int nextIndex = 1;
    public string replacementMemo = "";
}

[Serializable]
public class QrReplacementMemoEntry
{
    public string gameKey;
    public string savedAt;
    public string memo;
}
