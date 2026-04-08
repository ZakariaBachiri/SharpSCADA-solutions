using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;

namespace DataService
{
    public class ExpressionEval : IDisposable
    {
        Expression _param1;
        List<ITag> _tagList = new List<ITag>();
        public List<ITag> TagList
        {
            get
            {
                return _tagList;
            }
        }

        IDataServer _server;

        public ExpressionEval(IDataServer server)
        {
            _server = server;
            _param1 = Expression.Constant(this);
        }

        public Delegate Eval(string expression)
        {
            if (string.IsNullOrEmpty(expression)) return null;
            var lambda = ComplieRpnExp(RpnExpression(expression));
            if (lambda != null) return lambda.Compile();
            return null;
        }

        public Delegate WriteEval(string expression)
        {
            if (_server == null || string.IsNullOrEmpty(expression)) return null;
            if (_server[expression.ToUpper()] != null)
            {
                return new Func<object, int>((object value) => { return WriteTag(expression, value); });
            }
            return null;
        }

        public Func<int> WriteEval(string expression1, string expression2)
        {
            if (_server == null || string.IsNullOrEmpty(expression2)) return null;
            if (_server[expression1.ToUpper()] != null)
            {
                var dele = Eval(expression2);
                var funcbool = dele as Func<bool>;
                if (funcbool != null)
                    return () => { return WriteTag(expression1, funcbool()); };
                var funcint = dele as Func<int>;
                if (funcint != null)
                    return () => { return WriteTag(expression1, funcint()); };
                var funcfloat = dele as Func<float>;
                if (funcfloat != null)
                    return () => { return WriteTag(expression1, funcfloat()); };
                var funcstring = dele as Func<string>;
                if (funcstring != null)
                    return () => { return WriteTag(expression1, funcstring()); };
            }
            return null;
        }

        public static bool ValidationExpression(string expression)
        {
            return true;//Can add regex validation
        }

        /// <summary>
        /// Operator precedence level
        /// </summary>
        /// <param name="strOperator">Operator</param>
        /// <returns>Operator, space returns 0, error returns -1</returns>
        private static byte GetOperatorLevel(char strOperator)
        {
            switch (strOperator)
            {
                case '~':
                    return 10;
                case '*':
                case '/':
                case '%':
                    return 9;
                case '+':
                case '-':
                    return 8;
                case '>':
                case '<':
                    return 7;
                case '&':
                    return 6;
                case '^':
                    return 5;
                case '|':
                    return 4;
                case '=':
                case '!':
                case '?':
                    return 3;
                case '(':
                    return 2;
                case ')':
                    return 1;
                //case ':':
                default:
                    return 0;

            }
        }

        /// <summary>
        /// Convert infix expression to reverse Polish notation
        /// </summary>
        /// <param name="expression">Standard infix expression</param>
        /// <returns>Standard Reverse Polish notation expression</returns>
        public static List<string> RpnExpression(string expression)
        {
            //Add end marker
            //Define pop and push stack
            string[] strNum = expression.Split('~', '%', '>', '<', '=', '!', '&', '|', '?', '#', '^', '+', '-', '*', '/', '(', ')');
            if (strNum.Length < 2) return new List<string>() { expression };
            //Operator stack
            Stack<Operator> oper = new Stack<Operator>();
            //Define output stack
            List<string> output = new List<string>();

            //Define prefix expression character read pointer
            int i = 0;

            //Define current read number array pointer
            int n = -1;
            //Define operator precedence function
            Operator op = new Operator();
            //Output stack size
            int intStackCount = 0;

            //Read prefix expression left to right
            while (i < expression.Length)
            {
                //Read oneCharacter
                char strChar = expression[i];
                //Get character operator precedence
                if (strChar == '#') { i++; continue; }
                byte intLevel = GetOperatorLevel(strChar);
                if (intLevel == 0)
                //Push number directly to output stack
                {
                    while (n++ < strNum.Length)
                    {
                        if (strNum[n] != "")
                        {
                            output.Add(strNum[n]);
                            i += strNum[n].Length;
                            //Move array pointer
                            break;
                        }
                    }
                }
                else //Push operator char onto operator stack based on precedence
                {
                    if (oper.Count == 0)
                    {
                        //Operator stack is empty, push directly
                        oper.Push(new Operator(strChar, intLevel));
                        //Move character read pointer
                        i++;
                    }
                    else
                    {
                        op = oper.Peek();
                        if (intLevel > op.Level || intLevel == 2)
                        {
                            //Character level is higher than previous or operator is '(', push directly to operator stack
                            oper.Push(new Operator(strChar, intLevel));
                            //Move character read pointer
                            i++;
                        }
                        else
                        {
                            //If operator char precedence not higher than last in stack, pop stack until higher
                            intStackCount = oper.Count;
                            for (int m = 0; m < intStackCount; m++)
                            {
                                op = oper.Peek();
                                if (op.Level >= intLevel)
                                {
                                    //Pop operator and push to input stack
                                    char o = op.OperatorStack;
                                    if (!(o == ')' || o == '('))
                                    {
                                        output.Add(o.ToString());
                                    }
                                    oper.Pop();
                                    if (op.Level == 2)
                                    {
                                        //If previous operator is '(' then stop popping stack
                                        i++;
                                        break;
                                    }
                                }
                                else
                                {
                                    //Until operator has higher precedence than last in stack, then push
                                    oper.Push(new Operator(strChar, intLevel));
                                    i++;
                                    break;
                                }
                            }
                        }
                    }
                }
            }

            intStackCount = oper.Count;
            for (int m = 0; m < intStackCount; m++)
            {
                op = oper.Peek();
                output.Add(op.OperatorStack.ToString());
                oper.Pop();
            }

            return output;
        }

        /// <summary>
        /// Solve reverse Polish notation expression
        /// </summary>
        /// <param name="expression">StandardReverse Polish notation expression</param>
        /// <returns>RPN expression solution</returns>
        public LambdaExpression ComplieRpnExp(List<string> strNum)
        {
            _tagList.Clear();
            //SplitReverse Polish notation expression
            int intLenth = strNum.Count;
            if (intLenth == 0) return null;
            //Define number stack
            try
            {
                Stack<Expression> number = new Stack<Expression>();
                for (int i = 0; i < intLenth; i++)
                {
                    string expr = strNum[i];
                    switch (expr)
                    {
                        case "~":
                            if (number.Count > 0)
                            {
                                Expression left = number.Pop();
                                number.Push(Expression.Not(left));
                            }
                            break;
                        case "*":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(float))
                                        left = Expression.Convert(left, typeof(float));
                                    if (right.Type != typeof(float))
                                        right = Expression.Convert(right, typeof(float));
                                }
                                number.Push(Expression.Multiply(left, right));
                            }
                            break;
                        case "/":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(float))
                                        left = Expression.Convert(left, typeof(float));
                                    if (right.Type != typeof(float))
                                        right = Expression.Convert(right, typeof(float));
                                }
                                number.Push(Expression.Divide(left, right));
                            }
                            break;
                        case "%":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(int))
                                        left = Expression.Convert(left, typeof(int));
                                    if (right.Type != typeof(int))
                                        right = Expression.Convert(right, typeof(int));
                                }
                                number.Push(Expression.Modulo(left, right));
                            }
                            break;
                        case "+":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type == typeof(string) || right.Type == typeof(string))
                                {
                                    if (left.Type != typeof(string))
                                        left = Expression.Convert(left, typeof(object));
                                    if (right.Type != typeof(string))
                                        right = Expression.Convert(right, typeof(object));
                                    number.Push(Expression.Call(typeof(string).GetMethod("Concat", new Type[] { typeof(object), typeof(object) }), left, right));
                                }
                                else
                                {
                                    if (left.Type != right.Type)
                                    {
                                        if (left.Type != typeof(float))
                                            left = Expression.Convert(left, typeof(float));
                                        if (right.Type != typeof(float))
                                            right = Expression.Convert(right, typeof(float));
                                    }
                                    number.Push(Expression.Add(left, right));
                                }
                            }
                            break;
                        case "-":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(float))
                                        left = Expression.Convert(left, typeof(float));
                                    if (right.Type != typeof(float))
                                        right = Expression.Convert(right, typeof(float));
                                }
                                number.Push(Expression.Subtract(left, right));
                            }
                            break;
                        case ">":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(float))
                                        left = Expression.Convert(left, typeof(float));
                                    if (right.Type != typeof(float))
                                        right = Expression.Convert(right, typeof(float));
                                }
                                number.Push(Expression.GreaterThan(left, right));
                            }
                            break;
                        case "<":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(float))
                                        left = Expression.Convert(left, typeof(float));
                                    if (right.Type != typeof(float))
                                        right = Expression.Convert(right, typeof(float));
                                }
                                number.Push(Expression.LessThan(left, right));
                            }
                            break;
                        case "&":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                number.Push(Expression.And(left, right));
                            }
                            break;
                        case "^":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                number.Push(Expression.ExclusiveOr(left, right));
                            }
                            break;
                        case "|":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                number.Push(Expression.Or(left, right));
                            }
                            break;
                        case "=":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(float))
                                        left = Expression.Convert(left, typeof(float));
                                    if (right.Type != typeof(float))
                                        right = Expression.Convert(right, typeof(float));
                                }
                                number.Push(Expression.Equal(left, right));
                            }
                            break;
                        case "!":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(float))
                                        left = Expression.Convert(left, typeof(float));
                                    if (right.Type != typeof(float))
                                        right = Expression.Convert(right, typeof(float));
                                }
                                number.Push(Expression.NotEqual(left, right));
                            }
                            break;
                        case "?":
                            if (number.Count > 1)
                            {
                                Expression right = number.Pop();
                                Expression left = number.Pop();
                                if (left.Type != right.Type)
                                {
                                    if (left.Type != typeof(float))
                                        left = Expression.Convert(left, typeof(float));
                                    if (right.Type != typeof(float))
                                        right = Expression.Convert(right, typeof(float));
                                }
                                Expression test = number.Pop();
                                number.Push(Expression.Condition(test, left, right));
                            }
                            break;
                        default:
                            if (expr[0] == '@')
                            {
                                switch (expr.Substring(1).ToUpper())
                                {
                                    case "TIME":
                                        {
                                            Expression<Func<string>> f = () => DateTime.Now.ToShortTimeString();
                                            number.Push(f.Body);
                                        }
                                        goto lab1;
                                    case "DATE":
                                        {
                                            Expression<Func<string>> f = () => DateTime.Now.ToShortDateString();
                                            number.Push(f.Body);
                                        }
                                        goto lab1;
                                    case "DATETIME":
                                        {
                                            Expression<Func<string>> f = () => DateTime.Now.ToString();
                                            number.Push(f.Body);
                                        }
                                        goto lab1;
                                    case "APP":
                                        {
                                            Expression<Func<string>> f = () => AppDomain.CurrentDomain.FriendlyName;
                                            number.Push(f.Body);
                                        }
                                        goto lab1;
                                    case "NAME":
                                        {
                                            Expression<Func<string>> f = () => Environment.MachineName;
                                            number.Push(f.Body);
                                        }
                                        goto lab1;
                                    case "PATH":
                                        {
                                            Expression<Func<string>> f = () => Environment.CurrentDirectory;
                                            number.Push(f.Body);
                                        }
                                        goto lab1;
                                    case "USER":
                                        {
                                            Expression<Func<string>> f = () => Environment.UserName;
                                            number.Push(f.Body);
                                        }
                                        goto lab1;
                                    case "REGION":
                                        {
                                            Expression<Func<string>> f = () => System.Globalization.CultureInfo.CurrentCulture.Name;
                                            number.Push(f.Body);
                                        }
                                        goto lab1;
                                }
                            }
                            object result;
                            if (IsConstant(expr, out result))
                            {
                                number.Push(Expression.Constant(result));
                            }
                            else
                            {
                                number.Push(GetTagExpression(expr));
                            }
                        lab1:
                            break;
                    }
                }

                Expression d = number.Pop();
                return Expression.Lambda(d);
            }
            catch (Exception e) { return null; }
        }

        MethodInfo _boolinfo = typeof(ExpressionEval).GetMethod("GetBool");
        MethodInfo _floatinfo = typeof(ExpressionEval).GetMethod("GetFloat");
        MethodInfo _intinfo = typeof(ExpressionEval).GetMethod("GetInt");
        MethodInfo _stringinfo = typeof(ExpressionEval).GetMethod("GetString");

        public Expression GetTagExpression(string tagName)
        {
            if (_server == null) return Expression.Empty();
            ITag tag = _server[tagName];
            switch (tag.Address.VarType)
            {
                case DataType.BOOL:
                    return Expression.Call(_param1, _boolinfo, Expression.Constant(tagName));
                case DataType.BYTE:
                case DataType.WORD:
                case DataType.SHORT:
                case DataType.DWORD:
                case DataType.INT:
                    return Expression.Call(_param1, _intinfo, Expression.Constant(tagName));
                case DataType.FLOAT:
                    return Expression.Call(_param1, _floatinfo, Expression.Constant(tagName));
                case DataType.STR:
                    return Expression.Call(_param1, _stringinfo, Expression.Constant(tagName));
                default:
                    return Expression.Empty();
            }
        }

        public bool GetBool(string tagName)
        {
            if (_server == null) return false;
            ITag tag = _server[tagName];
            switch (tag.Address.VarType)
            {
                case DataType.BOOL:
                    return tag.Value.Boolean;
                case DataType.BYTE:
                    return Convert.ToBoolean(tag.Value.Byte);
                case DataType.WORD:
                    return Convert.ToBoolean(tag.Value.Word);
                case DataType.SHORT:
                    return Convert.ToBoolean(tag.Value.Int16);
                case DataType.DWORD:
                    return Convert.ToBoolean(tag.Value.DWord);
                case DataType.INT:
                    return Convert.ToBoolean(tag.Value.Int32);
                case DataType.FLOAT:
                    return Convert.ToBoolean(tag.Value.Single);
                case DataType.STR:
                    return Convert.ToBoolean(tag.ToString());
                default:
                    return false;
            }
        }

        public float GetFloat(string tagName)
        {
            if (_server == null) return 0f;
            ITag tag = _server[tagName];
            return tag.ScaleToValue(tag.Value);
        }

        public int GetInt(string tagName)
        {
            if (_server == null) return 0;
            ITag tag = _server[tagName];
            switch (tag.Address.VarType)
            {
                case DataType.BOOL:
                    return tag.Value.Boolean ? 1 : 0;
                case DataType.BYTE:
                    return tag.Value.Byte;
                case DataType.WORD:
                    return tag.Value.Word;
                case DataType.SHORT:
                    return tag.Value.Int16;
                case DataType.DWORD:
                    return (int)tag.Value.DWord;
                case DataType.INT:
                    return tag.Value.Int32;
                case DataType.FLOAT:
                    return Convert.ToInt32(tag.Value.Single);
                case DataType.STR:
                    return int.Parse(tag.ToString());
                default:
                    return 0;
            }
        }

        public string GetString(string tagName)
        {
            return _server == null ? null : _server[tagName].ToString();
        }

        public int WriteTag(string tagName, object value)
        {
            if (_server == null || value == null) return -1;
            ITag tag = _server[tagName];
            if (tag.Address.VarType == DataType.BOOL || tag.Address.VarType == DataType.STR)
                return tag.Write(value);
            else
            {
                float temp;
                string str = value as string;
                if (str == null) temp = Convert.ToSingle(value);
                else
                {
                    if (!float.TryParse(str, out temp))
                        return -1;
                }
                return tag.Write(tag.ValueToScale(temp));
            }
        }

        private bool IsConstant(string str, out object value)
        {
            if (str.Length > 1 & str[0] == '\'' && str[str.Length - 1] == '\'')
            {
                value = str.Trim('\'');
                return true;
            }
            string upp = str.ToUpper();
            if (upp == "TRUE")
            {
                value = true;
                return true;
            }
            else if (upp == "FALSE")
            {
                value = false;
                return true;
            }
            if (_server != null)
            {
                var tag = _server[upp];
                if (tag != null)
                {
                    if (!_tagList.Contains(tag))
                        _tagList.Add(tag);
                    value = null;
                    return false;
                }
            }
            int dotcount = 0;
            for (int i = 0; i < str.Length; i++)
            {
                char opr = str[i];
                if (opr < '0' || opr > '9')
                {
                    if (opr != '.')
                    {
                        value = str;
                        return true;
                    }
                    else
                    {
                        if (dotcount > 0)
                        {
                            value = str;
                            return true;
                        }
                        dotcount++;
                    }
                }
            }
            //value = (dotcount == 0 ? int.Parse(str) : float.Parse(str));
            if (dotcount == 0)
                value = int.Parse(str);
            else value = float.Parse(str);
            return true;
        }

        public void Clear()
        {
            //_param1 = null;
            _tagList.Clear();
            //_tagList = null;
        }

        public void Dispose()
        {
            _param1 = null;
            _tagList.Clear();
            _tagList = null;
            _boolinfo = _floatinfo = _stringinfo = null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    /// <summary>
    /// Operator structure
    /// </summary>
    public struct Operator
    {
        public char OperatorStack;
        public byte Level;
        public Operator(char OperatorStack, byte Level)
        {
            this.OperatorStack = OperatorStack;
            this.Level = Level;
        }
    }
}
