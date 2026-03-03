using System;
using System.Collections.Generic;

public class GamesResponse
{
    public List<Game> games { get; set; }
}

public class Game
{
    public string id { get; set; }
    public string title { get; set; }
    public string publisherId { get; set; }
    public Channels channels { get; set; }
    public FirestoreTimestamp? updatedAt { get; set; }
}

public class Channels
{
    public ChannelInfo dev { get; set; }
    public ChannelInfo qa { get; set; }
    public ChannelInfo prod { get; set; }
}

public class ChannelInfo
{
    public string latestVersionId { get; set; }
    public string latestSemver { get; set; }
    public DateTime? latestCreatedAt { get; set; }
}

public class FirestoreTimestamp
{
    public long _seconds;
    public int _nanoseconds;
}