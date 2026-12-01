namespace Shears.HitDetection
{
    public interface IBlockProvider
    {
        public bool CanBlock(in HitData data);
    }
}
