namespace ResourceInterface{
    public interface IResourceElementData
    {
        public byte Ammount {get;}
        public byte Type {get;}
    }

    public interface IDoubleResourceElementData : IResourceElementData
    {
        public byte SecondAmmount {get;}
    }
}