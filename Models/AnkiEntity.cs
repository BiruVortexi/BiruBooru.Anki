namespace BiruBooru.Anki;

public abstract class AnkiEntity
{
    public long Id { get; internal set; } = -1;
    
    public DateTime LastModified { get; internal set; }
}