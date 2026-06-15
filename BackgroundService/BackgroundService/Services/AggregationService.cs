using BackgroundService.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;

namespace BackgroundService.Services
{
    public class AggregationService : IAggregationService
    {
        private readonly IMongoCollection<BsonDocument> _telemetryCollection;

        public AggregationService(IMongoDatabase database)
        {
            _telemetryCollection = database.GetCollection<BsonDocument>("telemetry");
        }

        public async Task<List<BsonDocument>> AggregateAsync(CancellationToken token)
        {
            var pipeline = PipelineDefinition<BsonDocument, BsonDocument>.Create(new[]
            {
                // Обрізати сирі дані
                BsonDocument.Parse("{ $match: { $expr: { $gte: [ '$timestamp', { $subtract: [ '$$NOW', 10800000 ] } ] } } }"),
                // Даунсемплінг в 15-хвилинки
                BsonDocument.Parse(@"
                   {
                      $group: {
                         _id: {
                           deviceId: '$metadata.deviceId',
                           timeBucket: { $dateTrunc: { date: '$timestamp', unit: 'minute', binSize: 1 } }
                           },
                           deviceType: { $first: '$metadata.type' },
                                location: { $first: '$metadata.location' },
                                avg_temperature: { $avg: '$metrics.temperature' },
                                max_vibration: { $max: '$metrics.vibration' },
                                avg_rpm: { $avg: '$metrics.rpm' },
                                avg_current: { $avg: '$metrics.current' },
                                avg_flow_rate: { $avg: '$metrics.flow_rate' },
                                avg_inlet_pressure: { $avg: '$metrics.inlet_pressure' },
                                avg_outlet_pressure: { $avg: '$metrics.outlet_pressure' },
                                max_cavitation_index: { $max: '$metrics.cavitation_index' },
                                avg_voltage_dc: { $avg: '$metrics.voltage_dc' },
                                avg_current_dc: { $avg: '$metrics.current_dc' },
                                avg_power_ac: { $avg: '$metrics.power_ac' },
                                avg_soc: { $avg: '$metrics.soc' },
                                avg_bess_voltage: { $avg: '$metrics.voltage' },
                                avg_bess_current: { $avg: '$metrics.current' },
                                avg_oil_temperature: { $avg: '$metrics.oil_temperature' },
                                avg_load_percentage: { $avg: '$metrics.load_percentage' }
                            }
                        }"),

                        // Сортування
                        BsonDocument.Parse("{ $sort: { '_id.deviceId': 1, '_id.timeBucket': 1 } }"),

                        // Ковзне вікно
                        BsonDocument.Parse(@"
                        {
                            $setWindowFields: {
                                partitionBy: '$_id.deviceId',
                                sortBy: { '_id.timeBucket': 1 },
                                output: {
                                    rollingAvgTemp: { $avg: '$avg_temperature', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgOilTemp: { $avg: '$avg_oil_temperature', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingMaxVibration: { $max: '$max_vibration', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingMaxCavitation: { $max: '$max_cavitation_index', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgRpm: { $avg: '$avg_rpm', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgFlowRate: { $avg: '$avg_flow_rate', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgInletPressure: { $avg: '$avg_inlet_pressure', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgOutletPressure: { $avg: '$avg_outlet_pressure', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgCurrent: { $avg: '$avg_current', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgVoltageDc: { $avg: '$avg_voltage_dc', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgCurrentDc: { $avg: '$avg_current_dc', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgPowerAc: { $avg: '$avg_power_ac', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgSoc: { $avg: '$avg_soc', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgBessVoltage: { $avg: '$avg_bess_voltage', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgBessCurrent: { $avg: '$avg_bess_current', window: { range: [-5, 'current'], unit: 'minute' } },
                                    rollingAvgLoadPercentage: { $avg: '$avg_load_percentage', window: { range: [-5, 'current'], unit: 'minute' } }
                                }
                            }
                        }"),

                        // Проєкція в чисту структуру
                        BsonDocument.Parse(@"
                        {
                            $project: {
                                _id: 0,
                                deviceId: '$_id.deviceId',
                                timestamp: '$_id.timeBucket',
                                deviceType: 1,
                                location: 1,
                                metrics: {
                                    temperature: { $round: ['$avg_temperature', 2] },
                                    vibration: { $round: ['$max_vibration', 2] },
                                    rpm: { $round: ['$avg_rpm', 0] },
                                    current: { $round: ['$avg_current', 2] },
                                    flow_rate: { $round: ['$avg_flow_rate', 1] },
                                    inlet_pressure: { $round: ['$avg_inlet_pressure', 2] },
                                    outlet_pressure: { $round: ['$avg_outlet_pressure', 2] },
                                    cavitation_index: { $round: ['$max_cavitation_index', 3] },
                                    voltage_dc: { $round: ['$avg_voltage_dc', 1] },
                                    current_dc: { $round: ['$avg_current_dc', 2] },
                                    power_ac: { $round: ['$avg_power_ac', 2] },
                                    soc: { $round: ['$avg_soc', 1] },
                                    bess_voltage: { $round: ['$avg_bess_voltage', 1] },
                                    bess_current: { $round: ['$avg_bess_current', 2] },
                                    oil_temperature: { $round: ['$avg_oil_temperature', 2] },
                                    load_percentage: { $round: ['$avg_load_percentage', 0] }
                                },
                                rollingMetrics: {
                                    rollingAvgTemp: { $round: ['$rollingAvgTemp', 2] },
                                    rollingAvgOilTemp: { $round: ['$rollingAvgOilTemp', 2] },
                                    rollingMaxVibration: { $round: ['$rollingMaxVibration', 2] },
                                    rollingMaxCavitation: { $round: ['$rollingMaxCavitation', 3] },
                                    rollingAvgRpm: { $round: ['$rollingAvgRpm', 0] },
                                    rollingAvgFlowRate: { $round: ['$rollingAvgFlowRate', 1] },
                                    rollingAvgInletPressure: { $round: ['$rollingAvgInletPressure', 2] },
                                    rollingAvgOutletPressure: { $round: ['$rollingAvgOutletPressure', 2] },
                                    rollingAvgCurrent: { $round: ['$rollingAvgCurrent', 2] },
                                    rollingAvgVoltageDc: { $round: ['$rollingAvgVoltageDc', 1] },
                                    rollingAvgCurrentDc: { $round: ['$rollingAvgCurrentDc', 2] },
                                    rollingAvgPowerAc: { $round: ['$rollingAvgPowerAc', 2] },
                                    rollingAvgSoc: { $round: ['$rollingAvgSoc', 1] },
                                    rollingAvgBessVoltage: { $round: ['$rollingAvgBessVoltage', 1] },
                                    rollingAvgBessCurrent: { $round: ['$rollingAvgBessCurrent', 2] },
                                    rollingAvgLoadPercentage: { $round: ['$rollingAvgLoadPercentage', 0] }
                                }
                            }
                        }"),

                        // Беремо останній документ для кожного пристрою (найсвіжіший хвилинний пакет з ковзними метриками)
                        BsonDocument.Parse("{ $group: { _id: '$deviceId', latest: { $last: '$$ROOT' } } }")
                    });

            var cursor = await _telemetryCollection.AggregateAsync(pipeline,cancellationToken: token);
            return await cursor.ToListAsync(token);
        }
    }
}