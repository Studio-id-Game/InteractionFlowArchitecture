using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ResultAPI.Entities;
using System.Collections.Generic;

namespace InteractionFlow.Core.ExternalPorts
{
    /// <summary>
    /// メモリ上に生成済みの値を保持し、状態の取得・作成・削除を管理する Storage ポートを表します。
    /// </summary>
    /// <remarks>
    /// Storage は <c>GetOrCreate</c> で生成した値の所有者として扱われます。
    /// 値が <see cref="System.IDisposable"/> を実装している場合、削除時に破棄するか、破棄せず登録だけ解除するかを呼び出し側が選択できます。
    /// </remarks>
    public interface IStoragePort : IFlowNodeStateful
    {
        /// <summary>
        /// Storage ポートが FunctionPort レイヤーに属することを示します。
        /// </summary>
        FlowLayerTypes IFlowNode.Layer => FlowLayerTypes.FunctionPort;

        /// <summary>
        /// このノードが Storage 種別の FunctionPort であることを示します。
        /// </summary>
        FunctionPortTypes IFlowNode.FunctionTypes => FunctionPortTypes.Storage;

        /// <summary>
        /// 保持しているすべての値を登録から削除し、破棄可能な値は破棄します。
        /// </summary>
        /// <returns>
        /// 削除に成功した場合は成功結果。
        /// 削除できない値がある場合は、各失敗を <see cref="System.AggregateException"/> に集約した失敗結果。
        /// </returns>
        /// <remarks>
        /// 削除可否の事前検査で失敗した場合は、すべての登録を維持します。
        /// 検査を通過した後はすべての破棄可能な値の破棄を試み、登録を解除してから破棄例外を集約して送出します。
        /// </remarks>
        /// <exception cref="System.AggregateException">保持値の破棄中に 1 つ以上の例外が発生した場合。</exception>
        Result ClearAndDispose();

        /// <summary>
        /// 保持しているすべての値を、破棄せずに登録から削除します。
        /// </summary>
        /// <returns>
        /// 削除に成功した場合は成功結果。
        /// 削除できない値がある場合は、各失敗を <see cref="System.AggregateException"/> に集約した失敗結果。
        /// </returns>
        /// <remarks>削除可否の事前検査で失敗した場合は、すべての登録を維持します。</remarks>
        Result ClearWithoutDispose();
    }

    /// <summary>
    /// コンテキストからキーを解決し、キー単位でメモリ上の状態を管理する Storage ポートを表します。
    /// </summary>
    /// <typeparam name="TKey">状態を識別するキーの型。</typeparam>
    public interface IStoragePort<TKey> : IStoragePort
    {
        /// <summary>
        /// 指定されたコンテキストから、この Storage で使用するキーを取得します。
        /// </summary>
        /// <param name="context">キーを取得するフローコンテキスト。</param>
        /// <returns>取得できたキー。取得できない場合は失敗結果。</returns>
        Result<TKey> GetKey(IFlowContext context);

        /// <summary>
        /// 指定されたキーの値を保持しているかどうかを判定します。
        /// </summary>
        /// <param name="key">確認するキー。</param>
        /// <returns>キーに対応する値を保持している場合は <see langword="true"/>。</returns>
        bool ContainsKey(TKey key);

        /// <summary>
        /// 指定されたキーの値を登録から削除し、破棄可能な値は破棄します。
        /// </summary>
        /// <param name="key">削除する値のキー。</param>
        /// <returns>削除に成功した場合は成功結果、キーが存在しない場合や削除できない場合は失敗結果。</returns>
        /// <remarks>登録を解除してから値を破棄します。破棄が例外を送出した場合も、登録は解除済みです。</remarks>
        Result RemoveAndDispose(TKey key);

        /// <summary>
        /// 指定されたキーの値を、破棄せずに登録から削除します。
        /// </summary>
        /// <param name="key">削除する値のキー。</param>
        /// <returns>削除に成功した場合は成功結果、キーが存在しない場合や削除できない場合は失敗結果。</returns>
        Result RemoveWithoutDispose(TKey key);
    }

    /// <summary>
    /// キーと値の組をメモリ上に保持し、読み取り専用コレクションとして列挙できる Storage ポートを表します。
    /// </summary>
    /// <typeparam name="TKey">状態を識別するキーの型。</typeparam>
    /// <typeparam name="TValue">保持する値の型。</typeparam>
    public interface IStoragePort<TKey, TValue> : IStoragePort<TKey>, IReadOnlyCollection<KeyValuePair<TKey, TValue>>
    {
        /// <summary>
        /// 指定されたキーに対応する値を取得します。
        /// </summary>
        /// <param name="key">取得する値のキー。</param>
        /// <returns>キーに対応する値。存在しない場合は失敗結果。</returns>
        Result<TValue> Get(TKey key);

        /// <summary>
        /// 指定されたキーに対応する値を取得し、存在しない場合は新しい値を作成して取得します。
        /// </summary>
        /// <param name="key">取得または作成する値のキー。</param>
        /// <returns>取得または作成された値。作成に失敗した場合は失敗結果。</returns>
        /// <remarks>
        /// 新しく作成された値は Storage に登録され、Storage が所有する値として扱われます。
        /// </remarks>
        Result<TValue> GetOrCreate(TKey key);
    }
}
