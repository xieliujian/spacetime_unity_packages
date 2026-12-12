# 项目规则

## Git 提交规范

- 所有 git 提交信息使用简体中文，标题和正文都使用中文。
- 标题统一使用 `[模块] 说明` 格式，例如 `[GM] 新增 GM 模块和面板`、`[UGUI] 同步参考工程顶点颜色处理`。
- 不再使用 `feat(...)`、`fix(...)`、`chore(...)` 这类 Conventional Commits 前缀。
- 代码标识符、文件路径、命令和日志原文可以保持原样。
- 不使用英文句子作为提交标题。

## 独立仓库提交

- 本目录即 `spacetime_unity_packages` 独立仓库，对应模板仓库的 `client/spacetime_unity_packages` 子模块。
- 源码、配置和文档改动一律在本目录执行 `git add`、`git commit` 和 `git push origin main`。
- 不要从模板仓库的 `client/spacetime_unity_packages` 检出目录编辑子模块文件，也不要把子模块内的文件路径写进模板仓库的 `git add`。
- 独立仓库推送完成后，才回模板仓库执行 `git submodule update --remote -- client/spacetime_unity_packages`，再 `git add client/spacetime_unity_packages`，提交 `[子模块] 更新子模块指针` 并推送。
- 子模块停在 detached HEAD 时先切到 `main` 再提交；远端有新提交先拉取对齐，不使用强推覆盖远端历史。
