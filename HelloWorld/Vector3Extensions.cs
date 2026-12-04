using System.Numerics;

namespace HelloWorld;

internal static class Vector3Extensions
{
    extension(Vector3 vector3)
    {
        internal float this[int i]
        {
            get
            {
                return i switch
                {
                    0 => vector3.X,
                    1 => vector3.Y,
                    2 => vector3.Z,
                    _ => throw new IndexOutOfRangeException()
                };
            }
        }
    }
}