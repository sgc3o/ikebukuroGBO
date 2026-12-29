using System;
using System.Collections.Generic;

[Serializable]
public class QrUsageState
{
    public List<QrGameUsageState> games;
}

[Serializable]
public class QrGameUsageState
{
    public string gameKey;
    public int nextIndex = 1;
}
