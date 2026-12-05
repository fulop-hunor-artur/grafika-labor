using Silk.NET.Maths;

namespace GrafikaSzeminarium
{
    internal class ObjVertexTransformationData
    {
        public readonly Vector3D<float> Coordinates;

        public Vector3D<float> Normal => _Normal;
        
        private int aggregatedFaceCount;

        private Vector3D<float> _Normal = Vector3D<float>.One;

        public ObjVertexTransformationData(Vector3D<float> coordinates, Vector3D<float> initialNormal, int aggregatedFaceCount)
        {
            Coordinates = coordinates;
            _Normal = initialNormal.LengthSquared > 0
                ? Vector3D.Normalize(initialNormal)
                : Vector3D<float>.Zero;
            this.aggregatedFaceCount = aggregatedFaceCount;
        }

        internal void UpdateNormalWithContributionFromAFace(Vector3D<float> normal)
        {
            var newNormalToNormalize = aggregatedFaceCount == 0
                ? normal
                : (aggregatedFaceCount * _Normal + normal) / (aggregatedFaceCount + 1);

            if (newNormalToNormalize.LengthSquared > 0)
            {
                _Normal = Vector3D.Normalize(newNormalToNormalize);
            }

            ++aggregatedFaceCount;
        }
    }
}
