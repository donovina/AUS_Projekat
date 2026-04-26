using Common;
using Modbus.FunctionParameters;
using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection;

namespace Modbus.ModbusFunctions
{
    /// <summary>
    /// Class containing logic for parsing and packing modbus write coil functions/requests.
    /// </summary>
    public class WriteSingleCoilFunction : ModbusFunction
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WriteSingleCoilFunction"/> class.
        /// </summary>
        /// <param name="commandParameters">The modbus command parameters.</param>
        public WriteSingleCoilFunction(ModbusCommandParameters commandParameters) : base(commandParameters)
        {
            CheckArguments(MethodBase.GetCurrentMethod(), typeof(ModbusWriteCommandParameters));
        }

        /// <inheritdoc />
        public override byte[] PackRequest()
        {
            ModbusWriteCommandParameters p = (ModbusWriteCommandParameters)CommandParameters;

            byte[] request = new byte[12];

            Buffer.BlockCopy(BitConverter.GetBytes(IPAddress.HostToNetworkOrder((short)p.TransactionId)),0,request,0,2);
            Buffer.BlockCopy(BitConverter.GetBytes(IPAddress.HostToNetworkOrder((short)p.ProtocolId)),0,request,2,2);
            Buffer.BlockCopy(BitConverter.GetBytes(IPAddress.HostToNetworkOrder((short)p.Length)),0,request,4,2);

            request[6] = p.UnitId;
            request[7] = p.FunctionCode;
            
            Buffer.BlockCopy(BitConverter.GetBytes(IPAddress.HostToNetworkOrder((short)p.OutputAddress)),0,request,8,2);
            
            // ON  = 0xFF00
            // OFF = 0x0000
            ushort coilValue = p.Value == 0 ? (ushort)0x0000 : (ushort)0xFF00;

            Buffer.BlockCopy(BitConverter.GetBytes(IPAddress.HostToNetworkOrder((short)coilValue)),0,request,10,2);

            return request;
        }

        /// <inheritdoc />
        public override Dictionary<Tuple<PointType, ushort>, ushort> ParseResponse(byte[] response)
        {
            Dictionary<Tuple<PointType, ushort>, ushort> result = new Dictionary<Tuple<PointType, ushort>, ushort>();

            if (response == null || response.Length < 9)
            {
                return result;
            }

            ModbusWriteCommandParameters p = (ModbusWriteCommandParameters)CommandParameters;

            
            if (response[7] == p.FunctionCode + 0x80)
            {
                HandeException(response[8]);
            }

            if (response.Length < 12)
            {
                return result;
            }

            ushort address = (ushort)IPAddress.NetworkToHostOrder(BitConverter.ToInt16(response, 8));
            ushort rawValue = (ushort)IPAddress.NetworkToHostOrder(BitConverter.ToInt16(response, 10));

            // Modbus vraća 0xFF00 za ON, a 0x0000 za OFF.
            //ushort se kastuje jer da bi "1" ili "0" tretirao kao ushort a ne kao obican int
            ushort value = rawValue == 0xFF00 ? (ushort)1 : (ushort)0;

            result.Add(new Tuple<PointType, ushort>(PointType.DIGITAL_OUTPUT, address),value);

            return result;
        }
    }
}