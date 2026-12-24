/*
   Copyright 2012-2026 Marco De Salvo

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

     http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using NetTopologySuite.IO.GML2;
using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFGeoExpression represents a geographic expression to be applied on a query results table.
    /// </summary>
    public abstract class RDFGeoExpression : RDFExpression
    {
        #region Properties
        /// <summary>
        /// Answers if this is a geographic expression using right argument
        /// </summary>
        protected bool HasRightArgument => RightArgument != null;

        /// <summary>
        /// Reader for WKT spatial representation
        /// </summary>
        internal static readonly WKTReader WKTReader = new WKTReader();

        /// <summary>
        /// Writer for WKT spatial representation
        /// </summary>
        internal static readonly WKTWriter WKTWriter = new WKTWriter();

        /// <summary>
        /// Reader for GML spatial representation
        /// </summary>
        internal static readonly GMLReader GMLReader = new GMLReader();

        /// <summary>
        /// Writer for GML spatial representation
        /// </summary>
        internal static readonly GMLWriter GMLWriter = new GMLWriter();
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a geographic expression with given arguments
        /// </summary>
        protected RDFGeoExpression(RDFExpressionArgument leftArgument, RDFExpressionArgument rightArgument)
            : base(leftArgument, rightArgument) { }
        #endregion

        #region Methods
        /// <summary>
        /// Reads the geometry of the given WKT/GML literal in WGS84 Lon/Lat (null when its coordinate reference system is another one)
        /// </summary>
        internal static Geometry ReadGeometry(RDFTypedLiteral geographicLiteral)
        {
            Geometry geometry;
            if (geographicLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)
            {
                geometry = ReadWKT(geographicLiteral.Value, out string referenceSystemIRI);
                switch (referenceSystemIRI)
                {
                    //CRS84 is WGS84 with the longitude first and is also the system of a literal that names none
                    case null:
                    case "http://www.opengis.net/def/crs/OGC/1.3/CRS84":
                        break;

                    //EPSG:4326 is WGS84 with the latitude first
                    case "http://www.opengis.net/def/crs/EPSG/0/4326":
                        geometry.Apply(new RDFGeoConverter.AxisSwapFilter());
                        break;

                    //Coordinates of any other system would be placed in the wrong point of the globe
                    default: return null;
                }
            }
            else
            {
                geometry = GMLReader.Read(geographicLiteral.Value);
            }

            geometry.SRID = 4326;
            return geometry;
        }

        /// <summary>
        /// Reads the geometry of the given WKT value and the IRI of the coordinate reference system written before it (null when missing)
        /// </summary>
        internal static Geometry ReadWKT(string wktValue, out string referenceSystemIRI)
        {
            Match referenceSystem = RDFShims.WKTReferenceSystemRegex.Value.Match(wktValue);
            referenceSystemIRI = referenceSystem.Success ? referenceSystem.Groups[1].Value : null;

            //The IRI belongs to GeoSPARQL and not to WKT, so the reader gets only the text after it
            return WKTReader.Read(wktValue.Substring(referenceSystem.Length));
        }

        /// <summary>
        /// Applies the geographic expression on the given datarow
        /// </summary>
        internal override RDFPatternMember ApplyExpression(RDFTableRow row)
        {
            RDFTypedLiteral expressionResult = null;

            #region Guards
            if (LeftArgument is RDFVariable && !row.HasColumn(LeftArgument.ToString()))
                return null;
            if (RightArgument is RDFVariable && !row.HasColumn(RightArgument.ToString()))
                return null;
            #endregion

            try
            {
                #region Evaluate Arguments
                //Evaluate left argument (Expression VS Variable)
                RDFPatternMember leftArgumentPMember;
                if (LeftArgument is RDFExpression leftArgumentExpression)
                    leftArgumentPMember = leftArgumentExpression.ApplyExpression(row);
                else
                    leftArgumentPMember = row.GetPatternMember(LeftArgument.ToString());

                //Evaluate right argument (Expression VS Variable VS TypedLiteral)
                RDFPatternMember rightArgumentPMember;
                switch (RightArgument)
                {
                    case RDFExpression rightArgumentExpression:
                        rightArgumentPMember = rightArgumentExpression.ApplyExpression(row);
                        break;
                    case RDFVariable _:
                        rightArgumentPMember = row.GetPatternMember(RightArgument.ToString());
                        break;
                    default:
                        rightArgumentPMember = (RDFTypedLiteral)RightArgument;
                        break;
                }
                #endregion

                #region Calculate Result

                if (leftArgumentPMember is RDFTypedLiteral leftArgumentTypedLiteral
                     && leftArgumentTypedLiteral.HasGeographicDatatype())
                {
                    //Parse WGS84 WKT/GML left geometry
                    Geometry leftGeometry = ReadGeometry(leftArgumentTypedLiteral);
                    //Coordinates that are not Lon/Lat give no geographic result
                    if (leftGeometry == null)
                        return null;

                    //Short-circuit empty geometry evaluation
                    if (this is RDFGeoIsEmptyExpression)
                        return leftGeometry.IsEmpty ? RDFTypedLiteral.True : RDFTypedLiteral.False;

                    //Determine if requested GEO function needs right geometry
                    Geometry rightGeometry = null;
                    if (HasRightArgument)
                    {
                        //If so, it must be a well-formed GEO literal (WKT/GML)
                        if (rightArgumentPMember is RDFTypedLiteral rightArgumentTypedLiteral
                             && rightArgumentTypedLiteral.HasGeographicDatatype())
                        {
                            //Parse WGS84 WKT/GML right geometry
                            rightGeometry = ReadGeometry(rightArgumentTypedLiteral);
                            if (rightGeometry == null)
                                return null;
                        }

                        //Otherwise, return null to signal binding error
                        else
                        {
                            return null;
                        }
                    }

                    //Project both geometries with a single Lambert Azimuthal centered on them, so that metric results stay accurate wherever they lie
                    (double centerLongitude, double centerLatitude) = RDFGeoConverter.GetDynamicLAEACenter(leftGeometry, rightGeometry);
                    (MathTransform forwardTransform, MathTransform inverseTransform) = RDFGeoConverter.CreateDynamicLAEATransforms(centerLongitude, centerLatitude);
                    Geometry leftGeometryLAZ = RDFGeoConverter.ApplyTransform(leftGeometry, forwardTransform);
                    Geometry rightGeometryLAZ = rightGeometry == null ? null : RDFGeoConverter.ApplyTransform(rightGeometry, forwardTransform);

                    //Execute GEO functions on LAZ geometries
                    switch (this)
                    {
                        case RDFGeoBoundaryExpression _:
                        {
                            Geometry boundaryGeometryLAZ = leftGeometryLAZ.Boundary;
                            Geometry boundaryGeometryWGS84 = RDFGeoConverter.ApplyTransform(boundaryGeometryLAZ, inverseTransform);
                            string wktBoundaryGeometryWGS84 = WKTWriter.Write(boundaryGeometryWGS84).Replace("LINEARRING", "LINESTRING");
                            expressionResult = new RDFTypedLiteral(wktBoundaryGeometryWGS84, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
                            break;
                        }
                        case RDFGeoBufferExpression geoBufferExpression:
                        {
                            //Resolve the buffer meters (fixed value, or evaluated per-row expression)
                            double bufferMeters = geoBufferExpression.BufferMeters;
                            if (geoBufferExpression.BufferMetersExpression != null)
                            {
                                if (!(geoBufferExpression.BufferMetersExpression.ApplyExpression(row) is RDFTypedLiteral bufferMetersLiteral
                                       && bufferMetersLiteral.HasDecimalDatatype()
                                       && double.TryParse(bufferMetersLiteral.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out bufferMeters)))
                                    return null;
                            }
                            Geometry bufferGeometryLAZ = leftGeometryLAZ.Buffer(bufferMeters);
                            Geometry bufferGeometryWGS84 = RDFGeoConverter.ApplyTransform(bufferGeometryLAZ, inverseTransform);
                            expressionResult = new RDFTypedLiteral(WKTWriter.Write(bufferGeometryWGS84), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
                            break;
                        }
                        case RDFGeoContainsExpression _:
                            expressionResult = leftGeometryLAZ.Contains(rightGeometryLAZ) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoConvexHullExpression _:
                        {
                            Geometry convexHullGeometryLAZ = leftGeometryLAZ.ConvexHull();
                            Geometry convexHullGeometryWGS84 = RDFGeoConverter.ApplyTransform(convexHullGeometryLAZ, inverseTransform);
                            expressionResult = new RDFTypedLiteral(WKTWriter.Write(convexHullGeometryWGS84), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
                            break;
                        }
                        case RDFGeoCrossesExpression _:
                            expressionResult = leftGeometryLAZ.Crosses(rightGeometryLAZ) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoDifferenceExpression _:
                        {
                            Geometry differenceGeometryLAZ = leftGeometryLAZ.Difference(rightGeometryLAZ);
                            Geometry differenceGeometryWGS84 = RDFGeoConverter.ApplyTransform(differenceGeometryLAZ, inverseTransform);
                            expressionResult = new RDFTypedLiteral(WKTWriter.Write(differenceGeometryWGS84), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
                            break;
                        }
                        case RDFGeoDimensionExpression _:
                            expressionResult = new RDFTypedLiteral(Convert.ToString((int)leftGeometryLAZ.Dimension, CultureInfo.InvariantCulture), RDFModelEnums.RDFDatatypes.XSD_INTEGER);
                            break;
                        case RDFGeoDisjointExpression _:
                            expressionResult = leftGeometryLAZ.Disjoint(rightGeometryLAZ) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoDistanceExpression _:
                            expressionResult = new RDFTypedLiteral(Convert.ToString(leftGeometryLAZ.Distance(rightGeometryLAZ), CultureInfo.InvariantCulture), RDFModelEnums.RDFDatatypes.XSD_DOUBLE);
                            break;
                        case RDFGeoEgenhoferExpression geoEgenhoferExpression:
                        {
                            bool sfEgenhoferRelate = false;
                            switch (geoEgenhoferExpression.EgenhoferRelation)
                            {
                                case RDFQueryEnums.RDFGeoEgenhoferRelations.Contains:
                                    sfEgenhoferRelate = leftGeometryLAZ.Relate(rightGeometryLAZ, "T*TFF*FF*");
                                    break;
                                case RDFQueryEnums.RDFGeoEgenhoferRelations.CoveredBy:
                                    sfEgenhoferRelate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TFF*TFT**");
                                    break;
                                case RDFQueryEnums.RDFGeoEgenhoferRelations.Covers:
                                    sfEgenhoferRelate = leftGeometryLAZ.Relate(rightGeometryLAZ, "T*TFT*FF*");
                                    break;
                                case RDFQueryEnums.RDFGeoEgenhoferRelations.Disjoint:
                                    sfEgenhoferRelate = leftGeometryLAZ.Relate(rightGeometryLAZ, "FF*FF****");
                                    break;
                                case RDFQueryEnums.RDFGeoEgenhoferRelations.Equals:
                                    sfEgenhoferRelate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TFFFTFFFT");
                                    break;
                                case RDFQueryEnums.RDFGeoEgenhoferRelations.Inside:
                                    sfEgenhoferRelate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TFF*FFT**");
                                    break;
                                case RDFQueryEnums.RDFGeoEgenhoferRelations.Meet:
                                    sfEgenhoferRelate = leftGeometryLAZ.Relate(rightGeometryLAZ, "FT*******")
                                                        || leftGeometryLAZ.Relate(rightGeometryLAZ, "F**T*****")
                                                        || leftGeometryLAZ.Relate(rightGeometryLAZ, "F***T****");
                                    break;
                                case RDFQueryEnums.RDFGeoEgenhoferRelations.Overlap:
                                    sfEgenhoferRelate = leftGeometryLAZ.Relate(rightGeometryLAZ, "T*T***T**");
                                    break;
                            }
                            expressionResult = sfEgenhoferRelate ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        }
                        case RDFGeoEnvelopeExpression _:
                        {
                            Geometry envelopeGeometryLAZ = leftGeometryLAZ.Envelope;
                            Geometry envelopeGeometryWGS84 = RDFGeoConverter.ApplyTransform(envelopeGeometryLAZ, inverseTransform);
                            expressionResult = new RDFTypedLiteral(WKTWriter.Write(envelopeGeometryWGS84), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
                            break;
                        }
                        case RDFGeoEqualsExpression _:
                            expressionResult = leftGeometryLAZ.EqualsTopologically(rightGeometryLAZ) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoGetSRIDExpression _:
                            expressionResult = new RDFTypedLiteral($"http://www.opengis.net/def/crs/EPSG/0/{leftGeometry.SRID}", RDFModelEnums.RDFDatatypes.XSD_ANYURI);
                            break;
                        case RDFGeoIntersectionExpression _:
                        {
                            Geometry intersectionGeometryLAZ = leftGeometryLAZ.Intersection(rightGeometryLAZ);
                            Geometry intersectionGeometryWGS84 = RDFGeoConverter.ApplyTransform(intersectionGeometryLAZ, inverseTransform);
                            expressionResult = new RDFTypedLiteral(WKTWriter.Write(intersectionGeometryWGS84), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
                            break;
                        }
                        case RDFGeoIntersectsExpression _:
                            expressionResult = leftGeometryLAZ.Intersects(rightGeometryLAZ) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoIsSimpleExpression _:
                            expressionResult = leftGeometryLAZ.IsSimple ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoOverlapsExpression _:
                            expressionResult = leftGeometryLAZ.Overlaps(rightGeometryLAZ) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoRCC8Expression geoRCC8Expression:
                        {
                            bool sfRCSS8Relate = false;
                            switch (geoRCC8Expression.RCC8Relation)
                            {
                                case RDFQueryEnums.RDFGeoRCC8Relations.RCC8DC:
                                    sfRCSS8Relate = leftGeometryLAZ.Relate(rightGeometryLAZ, "FFTFFTTTT");
                                    break;
                                case RDFQueryEnums.RDFGeoRCC8Relations.RCC8EC:
                                    sfRCSS8Relate = leftGeometryLAZ.Relate(rightGeometryLAZ, "FFTFTTTTT");
                                    break;
                                case RDFQueryEnums.RDFGeoRCC8Relations.RCC8EQ:
                                    sfRCSS8Relate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TFFFTFFFT");
                                    break;
                                case RDFQueryEnums.RDFGeoRCC8Relations.RCC8NTPP:
                                    sfRCSS8Relate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TFFTFFTTT");
                                    break;
                                case RDFQueryEnums.RDFGeoRCC8Relations.RCC8NTPPI:
                                    sfRCSS8Relate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TTTFFTFFT");
                                    break;
                                case RDFQueryEnums.RDFGeoRCC8Relations.RCC8PO:
                                    sfRCSS8Relate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TTTTTTTTT");
                                    break;
                                case RDFQueryEnums.RDFGeoRCC8Relations.RCC8TPP:
                                    sfRCSS8Relate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TFFTTFTTT");
                                    break;
                                case RDFQueryEnums.RDFGeoRCC8Relations.RCC8TPPI:
                                    sfRCSS8Relate = leftGeometryLAZ.Relate(rightGeometryLAZ, "TTTFTTFFT");
                                    break;
                            }
                            expressionResult = sfRCSS8Relate ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        }
                        case RDFGeoRelateExpression geoRelateExpression:
                            expressionResult = leftGeometryLAZ.Relate(rightGeometryLAZ, geoRelateExpression.DE9IMRelation) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoSymDifferenceExpression _:
                        {
                            Geometry symDifferenceGeometryLAZ = leftGeometryLAZ.SymmetricDifference(rightGeometryLAZ);
                            Geometry symDifferenceGeometryWGS84 = RDFGeoConverter.ApplyTransform(symDifferenceGeometryLAZ, inverseTransform);
                            expressionResult = new RDFTypedLiteral(WKTWriter.Write(symDifferenceGeometryWGS84), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
                            break;
                        }
                        case RDFGeoTouchesExpression _:
                            expressionResult = leftGeometryLAZ.Touches(rightGeometryLAZ) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                        case RDFGeoUnionExpression _:
                        {
                            Geometry unionGeometryLAZ = leftGeometryLAZ.Union(rightGeometryLAZ);
                            Geometry unionGeometryWGS84 = RDFGeoConverter.ApplyTransform(unionGeometryLAZ, inverseTransform);
                            expressionResult = new RDFTypedLiteral(WKTWriter.Write(unionGeometryWGS84), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
                            break;
                        }
                        case RDFGeoWithinExpression _:
                            expressionResult = leftGeometryLAZ.Within(rightGeometryLAZ) ? RDFTypedLiteral.True : RDFTypedLiteral.False;
                            break;
                    }
                }
                #endregion
            }
            catch { /* Just a no-op, since type errors are normal when trying to face variable's bindings */ }

            return expressionResult;
        }
        #endregion
    }

    #region GEOConverter
    /// <summary>
    /// RDFGeoConverter is an helper for converting geometries between different coordinate systems
    /// </summary>
    internal static class RDFGeoConverter
    {
        #region Properties
        private static readonly CoordinateSystemFactory LAEASystemFactory = new CoordinateSystemFactory();
        private static readonly CoordinateTransformationFactory LAEATransformationFactory = new CoordinateTransformationFactory();
        #endregion

        #region Methods
        /// <summary>
        /// Creates the forward (WGS84 to LAEA) and inverse (LAEA to WGS84) transforms of a Lambert Azimuthal Equal-Area projection centered on the given point
        /// </summary>
        internal static (MathTransform forward, MathTransform inverse) CreateDynamicLAEATransforms(double centerLon, double centerLat)
        {
            List<ProjectionParameter> projectionParameters = new List<ProjectionParameter>
            {
                new ProjectionParameter("latitude_of_center", centerLat),
                new ProjectionParameter("longitude_of_center", centerLon),
                new ProjectionParameter("false_easting", 0),
                new ProjectionParameter("false_northing", 0)
            };
            IProjection projection = LAEASystemFactory.CreateProjection("DynLAEA", "Lambert_Azimuthal_Equal_Area", projectionParameters);
            ProjectedCoordinateSystem projectedCoordinateSystem = LAEASystemFactory.CreateProjectedCoordinateSystem(
                "DynLAEA", GeographicCoordinateSystem.WGS84, projection, LinearUnit.Metre,
                new AxisInfo("E", AxisOrientationEnum.East), new AxisInfo("N", AxisOrientationEnum.North));
            MathTransform forward = LAEATransformationFactory.CreateFromCoordinateSystems(GeographicCoordinateSystem.WGS84, projectedCoordinateSystem).MathTransform;
            MathTransform inverse = LAEATransformationFactory.CreateFromCoordinateSystems(projectedCoordinateSystem, GeographicCoordinateSystem.WGS84).MathTransform;
            return (forward, inverse);
        }

        /// <summary>
        /// Applies the given transform to a copy of the geometry
        /// </summary>
        internal static Geometry ApplyTransform(Geometry geometry, MathTransform transform)
        {
            Geometry transformedGeometry = geometry.Copy();
            transformedGeometry.Apply(new MathTransformFilter(transform));
            transformedGeometry.GeometryChanged();
            return transformedGeometry;
        }

        /// <summary>
        /// Gets the center of the LAEA projection for one WGS84 geometry (its centroid) or for two (the great-circle midpoint of their centroids)
        /// </summary>
        internal static (double centerLon, double centerLat) GetDynamicLAEACenter(Geometry wgs84Geometry, Geometry otherWgs84Geometry = null)
        {
            Point centroid = wgs84Geometry.Centroid;
            if (otherWgs84Geometry == null)
                return (centroid.X, centroid.Y);

            //A center halfway keeps distance(A,B) equal to distance(B,A) and halves the angular distance of both geometries from it
            //(the LAEA radial scale error grows as cos(c/2) with the angular distance c). Summing 3D unit vectors makes the midpoint right across the antimeridian too
            Point otherCentroid = otherWgs84Geometry.Centroid;
            double lonRadians = centroid.X * Math.PI / 180d;
            double latRadians = centroid.Y * Math.PI / 180d;
            double otherLonRadians = otherCentroid.X * Math.PI / 180d;
            double otherLatRadians = otherCentroid.Y * Math.PI / 180d;
            double sumX = Math.Cos(latRadians) * Math.Cos(lonRadians) + Math.Cos(otherLatRadians) * Math.Cos(otherLonRadians);
            double sumY = Math.Cos(latRadians) * Math.Sin(lonRadians) + Math.Cos(otherLatRadians) * Math.Sin(otherLonRadians);
            double sumZ = Math.Sin(latRadians) + Math.Sin(otherLatRadians);
            double horizontalLength = Math.Sqrt(sumX * sumX + sumY * sumY);

            //Antipodal centroids have no unique midpoint: any center is equally far from both
            if (Math.Sqrt(horizontalLength * horizontalLength + sumZ * sumZ) < 1e-9)
                return (centroid.X, centroid.Y);

            return (Math.Atan2(sumY, sumX) * 180d / Math.PI, Math.Atan2(sumZ, horizontalLength) * 180d / Math.PI);
        }
        #endregion

        #region Utilities
        /// <summary>
        /// AxisSwapFilter turns coordinates written with the latitude first into Lon/Lat
        /// </summary>
        internal sealed class AxisSwapFilter : ICoordinateSequenceFilter
        {
            public bool Done => false;
            public bool GeometryChanged => true;

            public void Filter(CoordinateSequence coordinateSequence, int index)
            {
                double latitude = coordinateSequence.GetX(index);
                coordinateSequence.SetX(index, coordinateSequence.GetY(index));
                coordinateSequence.SetY(index, latitude);
            }
        }

        private sealed class MathTransformFilter : ICoordinateSequenceFilter
        {
            private readonly MathTransform _mathTransform;
            public MathTransformFilter(MathTransform mathTransform) => _mathTransform = mathTransform;
            public bool Done => false;
            public bool GeometryChanged => true;

            public void Filter(CoordinateSequence coordinateSequence, int index)
            {
                double x = coordinateSequence.GetX(index);
                double y = coordinateSequence.GetY(index);
                double z = coordinateSequence.GetZ(index);
                _mathTransform.Transform(ref x, ref y, ref z);
                coordinateSequence.SetX(index, Math.Round(x, 8));
                coordinateSequence.SetY(index, Math.Round(y, 8));
                coordinateSequence.SetZ(index, Math.Round(z, 8));
            }
        }
        #endregion
    }
    #endregion
}