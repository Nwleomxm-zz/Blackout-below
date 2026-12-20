using System;
using UnityEngine;

// One spoken line in a simple dialogue exchange (Marco, Mayor via radio, etc.).
[Serializable]
public struct DialogueLine
{
    public string speaker;
    [TextArea(2, 5)] public string text;

    public DialogueLine(string speaker, string text)
    {
        this.speaker = speaker;
        this.text = text;
    }
}
